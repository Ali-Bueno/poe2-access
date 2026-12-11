"""Finds a function of one build in another and aligns their instructions; reanchor.py's matching half.

How it decides and how far it was measured: docs/research/exe-layouts.md, "Re-anchoring after a patch".
"""
import collections, difflib, re
from signatures import operands, tokens, MIN_FIXED, MAX_BYTES, np

WINDOW_TRIES = 40       # windows of the old function looked up in the new exe, nearest the site first
WINDOW_ENOUGH = 6       # votes for one function that end the lookup early
MIN_RATIO = 0.6         # share of normalized instructions two functions must have in common to be one function
FEATURE_LIMIT = 8       # callers, callees and strings followed per function when its own code no longer hits
ALIGN_REACH = 600       # instructions on either side of the site aligned in a large function
STRING_MIN = 4

REG = re.compile(r"\b(?:r\d+[dwb]?|[re]?[a-d]x|[re]?[sd]i|[re]?[sb]p|[a-d][lh]|[sd]il|[sb]pl|[xy]mm\d+)\b")
NUM = re.compile(r"\b(?:0x[0-9a-f]+|\d+)\b")
RIP = re.compile(r"\[rip [+-] 0x[0-9a-f]+\]")


def reg_kind(m):
    name = m.group(0)
    if name[1:3] == "mm":
        return name[0] + "mm"
    if name[0] == "r" and name[1].isdigit():
        return {"d": "r32", "w": "r16", "b": "r8"}.get(name[-1], "r64")
    return {"r": "r64", "e": "r32"}.get(name[0], "r16" if len(name) == 2 and name[1] in "xip" else "r8")


class Build:
    """An Exe with what matching needs: decoded functions, imports, strings and every rel32 target, each made once."""

    def __init__(self, exe):
        self.x = exe
        rdata = exe.pe.sec(".rdata")
        self.R0, self.R1 = rdata["va"], rdata["va"] + rdata["vsize"]
        self._funcs, self._imports, self._targets = {}, None, None

    def func(self, f):
        """(instructions, exact tokens, shape tokens) of function f; registers survive only in the exact ones."""
        if f not in self._funcs:
            ins = self.x.decode(f)
            exact = [self.token(x) for x in ins]
            shape = [REG.sub(reg_kind, t) for t in exact]
            self._funcs[f] = (ins, exact, shape)
        return self._funcs[f]

    def token(self, x):
        ops = x.op_str
        if "rip" in ops:
            target = x.address + x.size + x.disp
            name = self.imports().get(target) or self.string_at(target)
            ops = RIP.sub(lambda _: f"[@{name}]" if name else "[rip]", ops)
        return x.mnemonic + " " + NUM.sub("N", ops)

    def imports(self):
        """IAT slot -> imported name."""
        if self._imports is None:
            self._imports, img = {}, self.x.img
            va, size = self.x.pe.dirs[1]
            for d in range(va, va + size - 20, 20):
                lookup, _, _, name_rva, iat = np.frombuffer(img, "<u4", 5, d)
                if not name_rva:
                    break
                for k in range(0x10000):
                    entry = int(np.frombuffer(img, "<u8", 1, int(lookup or iat) + 8 * k)[0])
                    if not entry:
                        break
                    hint = entry & 0xFFFFFFFF
                    name = f"#{hint & 0xFFFF}" if entry >> 63 else self.cstr(hint + 2)
                    self._imports[int(iat) + 8 * k] = name
        return self._imports

    def cstr(self, a, limit=96):
        end = self.x.img.find(b"\0", a, a + limit)
        return self.x.img[a:end].decode("latin1") if end > a else ""

    def string_at(self, a):
        """The text a RIP-relative operand points at, when it is a readable string in .rdata (ASCII or UTF-16)."""
        if not self.R0 <= a < self.R1:
            return None
        img = self.x.img
        s = self.cstr(a)
        if len(s) >= STRING_MIN and s.isprintable() and img[a + len(s)] == 0:
            return '"' + s + '"'
        raw = img[a:a + 192]
        end = next((k for k in range(0, len(raw) - 1, 2) if raw[k] == 0 and raw[k + 1] == 0), None)
        if end and end >= 2 * STRING_MIN:
            w = raw[:end].decode("utf-16-le", "replace")
            if w.isprintable() and all(ord(c) < 0x3000 for c in w):
                return 'L"' + w + '"'
        return None

    def targets(self):
        """For every offset p of .text: the address a rel32 at p would reach from p + 4 (calls, RIP-relative loads)."""
        if self._targets is None:
            x = self.x
            rel = np.ndarray((len(x.text) - 3,), "<i4", buffer=x.text, strides=(1,))
            self._targets = rel + (np.arange(len(rel), dtype=np.int32) + np.int32(x.T0 + 4))
        return self._targets

    def refs(self, a):
        """Addresses of the rel32 operands that reach a."""
        return [int(p) + self.x.T0 for p in np.nonzero(self.targets() == a)[0]]

    def callers(self, f0):
        text, T0 = self.x.text, self.x.T0
        return [p - 1 for p in self.refs(f0) if text[p - 1 - T0] == 0xE8]

    def strings(self, s):
        """Addresses in .rdata where the string s (as string_at renders it) is stored, terminator included."""
        raw = s[2:-1].encode("utf-16-le") + b"\0\0" if s[0] == "L" else s[1:-1].encode("latin1") + b"\0"
        out, img = [], self.x.img
        p = img.find(raw, self.R0, self.R1)
        while p != -1:
            out.append(p)
            p = img.find(raw, p + 1, self.R1)
        return out


def has_run(sig, n=4):
    """Whether sig has n fixed bytes in a row, which the hit index needs to look it up quickly."""
    run = 0
    for t in sig:
        run = 0 if t == "??" else run + 1
        if run >= n:
            return True
    return False


def windows(ins, avoid):
    """(index, signature) for runs of whole instructions with MIN_FIXED fixed bytes, one per start, none touching avoid."""
    for i in range(len(ins)):
        sig = []
        for k in range(i, len(ins)):
            x = ins[k]
            if any(a < x.address + x.size and x.address < b for a, b in avoid):
                break
            sig += tokens(x)
            if len(sig) > MAX_BYTES:
                break
            if sum(t != "??" for t in sig) >= MIN_FIXED and has_run(sig):
                yield i, sig
                break


def vote_windows(old, new, f, site, avoid=()):
    """Looks the old function's own code up in the new exe: (Counter of new functions, anchors old index -> new address)."""
    ins = old.func(f)[0]
    found = sorted(windows(ins, avoid), key=lambda w: abs(w[0] - site))[:WINDOW_TRIES]
    votes, anchors = collections.Counter(), {}
    for i, sig in found:
        hit = new.x.hits(sig)
        if len(hit) == 1:
            g = new.x.func_of(hit[0])
            if g:
                votes[g] += 1
                anchors[i] = hit[0]
        if votes and votes.most_common(1)[0][1] >= WINDOW_ENOUGH:
            break
    return votes, anchors


def ratio(old, new, f, g):
    """Share of normalized instructions f and g have in common, 0 below MIN_RATIO or when their sizes are far apart."""
    a, b = old.func(f)[2], new.func(g)[2]
    if not 0.5 <= len(b) / max(1, len(a)) <= 2:
        return 0.0
    sm = difflib.SequenceMatcher(None, a, b, autojunk=False)
    if sm.real_quick_ratio() < MIN_RATIO or sm.quick_ratio() < MIN_RATIO:
        return 0.0
    r = sm.ratio()
    return r if r >= MIN_RATIO else 0.0


def by_features(old, new, f):
    """Candidate new functions scored by the strings the old one references, its callers and its callees."""
    ins, exact, _ = old.func(f)
    score, why = collections.Counter(), collections.defaultdict(list)
    names = dict.fromkeys(m[2:-1] for t in exact for m in re.findall(r"\[@[^\]]+\]", t))
    for s in [s for s in names if s[0] in "\"L"][:2 * FEATURE_LIMIT]:
        funcs = {new.x.func_of(r) for a in new.strings(s) for r in new.refs(a)} - {None}
        for g in funcs:
            score[g] += 1 / len(funcs)
            why[g].append(f"string {s[:24]!r}")
    for c in old.callers(f[0])[:FEATURE_LIMIT]:
        g = follow_call(old, new, c, f[0])
        if g:
            score[g] += 1
            why[g].append(f"called from {c:#x}")
    callees = dict.fromkeys(int(x.op_str, 16) for x in ins if x.mnemonic == "call" and x.op_str.startswith("0x"))
    for h in list(callees)[:FEATURE_LIMIT]:
        hf = old.x.func_of(h)
        if not hf or hf[0] != h:
            continue
        votes, _ = vote_windows(old, new, hf, 0)
        if votes and votes.most_common(1)[0][1] >= 2:
            hn = votes.most_common(1)[0][0][0]
            funcs = {new.x.func_of(c) for c in new.callers(hn)} - {None}
            for g in funcs:
                score[g] += 1 / len(funcs)
                why[g].append(f"calls {hn:#x}")
    return score, why


def follow_call(old, new, call, callee):
    """The callee's new start, read from the matched caller at the call aligned with the old one."""
    cf = old.x.func_of(call)
    if not cf:
        return None
    i = next((k for k, x in enumerate(old.func(cf)[0]) if x.address == call), None)
    if i is None:
        return None
    votes, anchors = vote_windows(old, new, cf, i)
    if not votes or votes.most_common(1)[0][1] < 2:
        return None
    g = votes.most_common(1)[0][0]
    j = align(old, new, cf, g, i, anchors)
    if not j:
        return None
    y = new.func(g)[0][j[0]]
    if y.mnemonic != "call" or not y.op_str.startswith("0x"):
        return None
    h = new.x.func_of(int(y.op_str, 16))
    return h if h and h[0] == int(y.op_str, 16) else None


def match(old, new, f, site, avoid=()):
    """(new function, evidence, anchors) for old function f, or (None, evidence, {}) when nothing is sure enough."""
    votes, anchors = vote_windows(old, new, f, site, avoid)
    top = votes.most_common(2)
    if top and top[0][1] >= 2 and (len(top) == 1 or top[0][1] >= 2 * top[1][1]):
        g, n = top[0]
        r = ratio(old, new, f, g)
        if r:
            return g, f"{n} of its code windows hit it, {r:.0%} alike", {i: a for i, a in anchors.items()
                                                                          if new.x.func_of(a) == g}
        return None, f"{n} windows hit {g[0]:#x}, which is not alike", {}
    score, why = by_features(old, new, f)
    ranked = [(ratio(old, new, f, g), s, g) for g, s in score.most_common(3)]
    ranked = sorted((r for r in ranked if r[0]), reverse=True)
    if ranked and (len(ranked) == 1 or ranked[0][0] - ranked[1][0] >= 0.1):
        r, s, g = ranked[0]
        return g, f"{', '.join(why[g][:3])}; {r:.0%} alike", {}
    shown = ", ".join(f"{g[0]:#x} ({r:.0%})" for r, _, g in ranked) or "none"
    return None, f"{sum(votes.values())} window hits; by strings, callers and callees: {shown}", {}


def align(old, new, f, g, s, anchors):
    """(index in g aligned with instruction s of f, how, equal instructions on its shorter side): exact tokens first,
    then registers abstracted; None when the site falls in code that changed."""
    ins_o, ins_n = old.func(f)[0], new.func(g)[0]
    index_n = {x.address: k for k, x in enumerate(ins_n)}
    lo, hi = max(0, s - ALIGN_REACH), s + ALIGN_REACH
    near = sorted(((abs(i - s), i, index_n[a]) for i, a in anchors.items() if a in index_n))
    guess = near[0][2] + s - near[0][1] if near else s * len(ins_n) // max(1, len(ins_o))
    lo_n, hi_n = max(0, guess - s + lo - ALIGN_REACH // 2), guess + (hi - s) + ALIGN_REACH // 2
    for level in (1, 2):
        a, b = old.func(f)[level][lo:hi], new.func(g)[level][lo_n:hi_n]
        for tag, i1, i2, j1, j2 in difflib.SequenceMatcher(None, a, b, autojunk=False).get_opcodes():
            if not i1 <= s - lo < i2:
                continue
            j = j1 + s - lo - i1
            margin = min(s - lo - i1, i2 - 1 - (s - lo))
            if tag == "equal":
                return j + lo_n, ("exact" if level == 1 else "shape"), margin
            if tag == "replace" and i2 - i1 == j2 - j1 and old.func(f)[2][s] == new.func(g)[2][j + lo_n]:
                return j + lo_n, "replaced", 0
            break
    return None
