"""Makes the signatures of catalog/code-fields.txt that a recompile is least likely to break, from two builds' exes.

A signature is kept when it hits once and reads the right value in both exes, from as many functions as there are. The two
exes' functions are matched first (codepairs.py), so a site is an instruction both have; a site counts as the field's only
with a proof, named in the evidence: "known" (a signature the catalog had), "seed" (the instruction one of those reads),
"object" (its base register holds what a seed's does: the same call's result, the same argument, in both exes), "object in
one" (in one of them) or "moved" (the operand went from the field's old value to its new one, at an offset so large that
few objects reach it). docs/research/exe-layouts.md, "Signatures that last".

  py -B tools/exe_reader/durable.py <old exe> <new exe> [options]
    --others <exe ...>      other builds each signature is tried on
    --known <catalog ...>   catalogs whose signatures are the seeds, besides catalog/code-fields.txt
    --fields <tsv>          another file of fields than durable.tsv
    --only <text>           the fields whose name starts so
    --write <evidence.json> rewrites catalog/code-fields.txt's lines and that file
    --holdout               what the old exe and the --known catalogs alone would have given, judged on the new exe

The fields are tools/exe_reader/durable.tsv: name, target, struct (the fields of one prove each other; # after it: the
value is an immediate, not a displacement), value in the old exe (? to find it), value in the new one and, when no signature
reads it yet, where the struct's address comes from: component:<name> (what the game's getter of that component returns),
at:<rva> (the base of that instruction of the new exe) or arg<n>:<rva> (an argument of that function).

What the catalog already reads counts as proven, so a wrong line proves more wrong ones: after a bad --write, put the
catalog back from git before the next. POE2_INDEX names a folder for the two exes' indexes (2 GB); needs capstone and
numpy, and 8 GB of memory.
"""
import collections, json, os, re, sys
import capstone
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from signatures import CATALOG, Exe, MAX_BYTES, MIN_FIXED, md, np, operands, tokens
from codepairs import Pairs
from objects import Objects

MOST = 8                # signatures per field
WANTED = 5              # functions a field should have before a site of the new exe alone is not worth adding
FEWEST = 3              # functions proved in both exes before one proved in a single exe is not needed
BEFORE, AFTER = 4, 14   # instructions around the field's own a signature may take
LOOSE_BYTES = 3         # bytes two builds may differ in (a register chosen otherwise), wildcarded
CHANCE = 0.005          # functions expected to read a struct's fields by accident, at most, for them to prove it
COMMON = 0.05           # share of functions reading an offset past which it proves nothing
NEAR = 0x10             # fields this near are read together in any struct's copy, so they prove no more than one of them
MOVED_AT_MOST = 60      # functions an operand made the field's move in, at most, and
MOVED_FROM = 0x1000     # the least offset, for that alone to prove it: smaller ones move alike in unrelated structs
FIELDS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "durable.tsv")
CANDIDATES = 400        # sites tried per field
GETTER = (20, 50)       # instructions of a component's getter


def rows_of(path):
    for row in open(path, encoding="utf-8"):
        row = row.rstrip("\n")
        yield row, (row.split("\t") if row.strip() and not row.startswith("#") else None)


def parse_fields(path, catalogs):
    known = collections.defaultdict(list)
    for c in catalogs:
        for _, cols in rows_of(c):
            if cols and len(cols) > 4:
                known[cols[0], cols[1]] += [s for s in cols[4:] if s not in known[cols[0], cols[1]]]
    out = []
    for _, c in rows_of(path):
        if c:
            out.append(dict(name=c[0], target=c[1], struct=c[2].rstrip("#"), kind="imm" if c[2].endswith("#") else "disp",
                            old=None if c[3] == "?" else int(c[3], 16), new=int(c[4], 16),
                            origin=c[5].split() if len(c) > 5 else [], sigs=known[c[0], c[1]]))
    return out


def window(x, i, before, after):
    """The instructions around number i of an Index's exe, those of its own function."""
    X, I = x.exe, x.ins
    f = x.func_of_ins[i]
    a, b = max(int(x.first[f]), i - before), min(int(x.first[f + 1]) - 1, i + after)
    start, end = int(I["at"][a]), int(I["at"][b]) + int(I["size"][b])
    return list(md.disasm(X.img[start:end], start)), i - a


def field_tokens(x, kind, mark):
    places = operands(x)
    at = places[0 if kind == "disp" else 1]
    return tokens(x, at[0] if mark and at else None) if at or not mark else None


def merged(a, b, kind, mark):
    """(tokens right in both builds, bytes that differ) of one instruction of each, or None when they are not the same one."""
    if a.mnemonic != b.mnemonic or a.size != b.size or operands(a) != operands(b):
        return None
    ta, tb = field_tokens(a, kind, mark), field_tokens(b, kind, mark)
    if ta is None or tb is None or len(ta) != len(tb):
        return None
    out = [t if t == u else "??" for t, u in zip(ta, tb)]
    return out, sum(t != u for t, u in zip(ta, tb))


def fixed(sig):
    return sum(t not in ("^", "??") for t in sig)


def longest_run(sig):
    best = run = 0
    for t in sig:
        run = run + 1 if t not in ("^", "??") else (run if t == "^" else 0)
        best = max(best, run)
    return best


def build(rows, at, unique):
    """The shortest signature over rows (each instruction's tokens, None where it cannot be used) holding row `at`."""
    found = []
    for back in range(0, BEFORE + 1):
        if at - back < 0 or any(r is None for r in rows[at - back:at + 1]):
            break
        sig = []
        for k in range(at - back, len(rows)):
            if rows[k] is None:
                break
            sig = sig + rows[k]
            if len(sig) - 1 > MAX_BYTES:
                break
            if k >= at and fixed(sig) >= MIN_FIXED and longest_run(sig) >= 4 and unique(sig):
                while sig[-1] == "??" and sig[-2] != "^" and k > at:
                    shorter = sig[:-1]
                    if not unique(shorter):
                        break
                    sig = shorter
                found.append(sig)
                break
    return sorted(found, key=len)


def width(x, i):
    """How much of the field instruction number i reads: 1 to 64 bytes; None when it takes its address, or reads nothing."""
    at = int(x.ins["at"][i])
    y = next(md.disasm(x.exe.img[at:at + int(x.ins["size"][i])], at))
    return next((o.size for o in y.operands if o.type == capstone.x86.X86_OP_MEM), None) if y.mnemonic != "lea" else None


def same_width(x, sites, seeds):
    """The sites that read as much as the seeds do (or, with no seed, as most of them): another struct's field is often of another size."""
    if not len(sites):
        return np.zeros(0, bool)
    sizes = [width(x, i) for i in sites]
    wanted = {width(x, i) for i in seeds} - {None}
    if not wanted:
        known = collections.Counter(w for w in sizes if w)
        wanted = {known.most_common(1)[0][0]} if known else set()
    return np.array([w is None or w in wanted for w in sizes])


class Study:
    def __init__(self, old, new, others=(), holdout=False):
        self.pairs = Pairs(old, new)
        self.old, self.new = self.pairs.old, self.pairs.new
        for x in (self.old, self.new):
            x.exe = Exe(x.path).index()
        self.others = [Exe(p).index() for p in others]
        self.getters = {id(x): self._getters(x) for x in (self.old, self.new)}
        self.objects = {id(x): Objects(x, self.getters[id(x)]) for x in (self.old, self.new)}
        p = self.pairs
        self.to_new = np.full(len(self.old.ins), -1, np.int64)
        self.to_new[p.o] = p.n
        self.run = np.zeros(len(self.old.ins), np.int32)
        self.run[p.o] = p.run
        self.matched = len(p.fo)

    # -- proofs ------------------------------------------------------------------------------------------------------

    def seeds(self, x, sigs, value):
        """Instructions of x the known signatures read the value at."""
        out = []
        for s in sigs:
            toks = s.split()
            hit = x.exe.hits([t for t in toks if t != "^"])
            if len(hit) == 1:
                at = hit[0] + toks.index("^")
                i = x.instruction(at)
                I = x.ins[i]
                if value == (int(I["disp"]) if at - int(I["at"]) == I["dispat"] and I["dispsize"] else int(I["imm"])):
                    out.append(i)
        return sorted(set(out))

    def sites(self, x, value, kind):
        """Instructions with that displacement off a register, or that immediate."""
        I = x.ins
        if kind == "disp":
            return np.nonzero((I["disp"] == value) & (I["dispsize"] == (1 if value < 0x80 else 4)) & (I["base"] >= 0))[0]
        return np.nonzero((I["imm"] == value) & (I["immsize"] == (1 if value < 0x80 else 4)))[0]

    def chance(self, x, instructions):
        """The share of functions with one of these instructions."""
        return len(np.unique(x.func_of_ins[instructions])) / max(1, len(x.funcs))

    def unlikely(self, shares, total):
        """Whether reads of several fields ({value: share of functions reading it}) are too many to be chance."""
        apart, last = [], None
        for v in sorted(shares):
            if last is not None and v - last < NEAR:
                apart[-1] = min(apart[-1], shares[v])
            else:
                apart.append(shares[v])
            last = v
        return len(apart) >= 2 and total * float(np.prod(apart)) < CHANCE

    def by_moves(self, fields):
        """(old keys, new keys) of the bases through which a function both exes have reads several of the struct's fields
        that moved, each where it was in the old one and where it is in the new one, three times as many as it reads anywhere else: a
        constructor of another class that reads every offset there is has most of them elsewhere."""
        got, astray, share = collections.defaultdict(set), collections.defaultdict(set), {}
        A, B = self.old.ins, self.new.ins
        for f in fields:
            if f["old"] is None or f["old"] == f["new"] or f["kind"] == "imm":
                continue
            i = self.sites(self.old, f["old"], "disp")
            j = self.to_new[i]
            i, j = i[j >= 0], j[j >= 0]
            right = B["disp"][j] == f["new"]
            share[f["new"]] = max(1, len(np.unique(self.old.func_of_ins[i[right]]))) / self.matched
            for a, b in set(zip(A["base"][i[~right]].tolist(), B["base"][j[~right]].tolist())):
                astray[a, b].add(f["new"])
            if share[f["new"]] > COMMON:
                continue
            for a, b in set(zip(A["base"][i[right]].tolist(), B["base"][j[right]].tolist())):
                got[a, b].add(f["new"])
        sure = [nodes for nodes, values in got.items() if len(values) >= 3 * len(astray[nodes]) and min(nodes) >= 0
                and self.unlikely({v: share[v] for v in values}, self.matched)]
        ko, kn = self.objects[id(self.old)].key, self.objects[id(self.new)].key
        return {int(ko[a]) for a, _ in sure}, {int(kn[b]) for _, b in sure}

    @staticmethod
    def _getters(x):
        """{function's address: the component it returns}: the game's getters are short and name the component."""
        size, f = np.diff(x.first), x.func_of_ins
        at = np.nonzero((x.ins["target"] > x.exe.T1) & (size[f] >= GETTER[0]) & (size[f] <= GETTER[1]))[0]
        out = {}
        for i in at:
            raw = x.exe.img[int(x.ins["target"][i]) - 1:int(x.ins["target"][i]) + 40]
            m = re.match(rb"\0([A-Z][A-Za-z]{2,30})\0", raw)
            if m:
                out[int(x.funcs["start"][x.func_of_ins[i]])] = m.group(1).decode()
        return out

    def getter(self, x, name):
        """The key of what the game's getter of a component returns: of the short functions naming it, the one most places call."""
        calls = [(int((x.ins["target"] == start).sum()), start) for start, n in self.getters[id(x)].items() if n == name]
        return self.objects[id(x)].ret_key(max(calls)[1]) if calls else None

    def origins(self, x, text):
        """The key an origin of the fields' file names in x; None when x does not have it."""
        kind, _, where = text.partition(":")
        o = self.objects[id(x)]
        if kind == "component":
            return self.getter(x, where)
        rva = int(where, 16)
        if kind == "at":
            i = self.new.instruction(rva)
            if x is self.old:
                found = np.nonzero(self.to_new == i)[0]
                i = int(found[0]) if len(found) else -1
            return int(o.base[i]) if i >= 0 else None
        f = self.new.function(rva)
        if x is self.old:
            back = dict(zip(self.pairs.fn.tolist(), self.pairs.fo.tolist()))
            f = back.get(f, -1)
        return int(o.arg_key(np.array([f]), np.array([int(kind[3:])]))[0]) if f >= 0 else None

    def types(self, fields, holdout=False):
        """(old keys, new keys, seeds by field and exe): the origins holding the struct these fields belong to."""
        keys, seeds = [], {}
        for x, key in ((self.old, "old"), (self.new, "new")):
            if holdout and x is self.new:
                keys.append(np.zeros(0, np.uint64))
                continue
            o = self.objects[id(x)]
            start = set()
            for f in fields:
                if f[key] is None:
                    continue
                s = self.seeds(x, f["sigs"], f[key])
                seeds[f["name"], key] = s
                start |= {int(o.base[i]) for i in s if x.ins["base"][i] >= 0 and x.ins["disp"][i] == f[key]}
            start |= {self.origins(x, t) for f in fields for t in f["origin"]} - {None}
            if not holdout:
                start |= self.by_moves(fields)[0 if x is self.old else 1]
            keys.append(o.spread(sorted(start)))
        return keys[0], keys[1], seeds

    # -- signatures --------------------------------------------------------------------------------------------------

    def right(self, X, sig, size, value):
        toks = [t for t in sig if t != "^"]
        hit = X.hits(toks)
        if len(hit) != 1:
            return False
        at = hit[0] + sig.index("^")
        return int.from_bytes(X.img[at:at + size], "little", signed=size > 1) == value

    def both(self, io, jn, f, kind, size):
        """Signatures right in both exes for one site, shortest first."""
        wo, ao = window(self.old, io, BEFORE, AFTER)
        wn, an = window(self.new, jn, BEFORE, AFTER)
        lo = min(ao, an)
        wo, wn = wo[ao - lo:], wn[an - lo:]
        rows, loose = [], 0
        for k in range(min(len(wo), len(wn))):
            m = merged(wo[k], wn[k], kind, k == lo)
            rows.append(m[0] if m and m[1] <= LOOSE_BYTES else None)
        if len(rows) <= lo or rows[lo] is None:
            return []
        return build(rows, lo, lambda s: self.right(self.new.exe, s, size, f["new"]) and self.right(self.old.exe, s, size, f["old"]))

    def single(self, x, i, value, kind, size):
        w, at = window(x, i, BEFORE, AFTER)
        rows = [field_tokens(y, kind, k == at) for k, y in enumerate(w)]
        if rows[at] is None:
            return []
        return build(rows, at, lambda s: self.right(x.exe, s, size, value))

    def older(self, sig, size, values):
        """In how many of the other exes the signature hits once and reads one of the values."""
        return sum(any(self.right(X, sig, size, v) for v in values) for X in self.others)

    def field(self, f, types, seeds):
        """[(signature, evidence)] for one field, the best first."""
        told, tnew = types
        size = 1 if f["new"] < 0x80 else 4
        po, pn = self.pairs.o, self.pairs.n
        chosen, per_func = [], collections.Counter()
        immediate = f.get("kind") == "imm"
        kind = "imm" if immediate else "disp"
        oo, on = self.objects[id(self.old)], self.objects[id(self.new)]
        so = self.sites(self.old, f["old"], kind)
        partner = self.to_new[so]
        so, partner = so[partner >= 0], partner[partner >= 0]
        J = self.new.ins[partner]
        ok = (J["disp"] == f["new"]) & (J["dispsize"] == size) & (J["base"] >= 0) if not immediate else (J["imm"] == f["new"]) & (J["immsize"] == size)
        so, partner = so[ok], partner[ok]
        seeded = set(seeds.get((f["name"], "old"), []))
        seeded_new = set(seeds.get((f["name"], "new"), []))
        seed_funcs = {int(self.old.func_of_ins[i]) for i in seeded} if immediate else set()
        seed_funcs_new = {int(self.new.func_of_ins[i]) for i in seeded_new} if immediate else set()
        if immediate:
            proofs = ["seed" if int(i) in seeded or int(j) in seeded_new or int(self.old.func_of_ins[i]) in seed_funcs
                      or int(self.new.func_of_ins[j]) in seed_funcs_new else "" for i, j in zip(so, partner)]
        else:
            to, tn = np.isin(oo.base[so], told), np.isin(on.base[partner], tnew)
            proofs = ["seed" if int(i) in seeded or int(j) in seeded_new else "object" if a and b else "object in one" if a or b else ""
                      for i, j, a, b in zip(so, partner, to, tn)]
        moved = f["old"] != f["new"] and f["new"] >= MOVED_FROM and len(np.unique(self.old.func_of_ins[so])) <= MOVED_AT_MOST
        sites = []
        for i, j, proof in zip(so.tolist(), partner.tolist(), proofs):
            if not proof and moved:
                proof = "moved"
            if proof:
                sites.append((("seed", "object", "object in one", "moved").index(proof), -int(self.run[i]), i, j, proof))
        sites.sort()
        sites = sites[:CANDIDATES]
        if not immediate and sites:
            alike = same_width(self.new, [j for _, _, _, j, _ in sites], seeded_new)
            sites = [site for site, ok in zip(sites, alike) if ok or site[4] == "seed"]
        if len({self.new.func_of_ins[j] for _, _, _, j, proof in sites if proof != "object in one"}) >= FEWEST:
            sites = [site for site in sites if site[4] != "object in one"]
        found = []
        for _, _, i, j, proof in sites:
            fo, fn = int(self.old.func_of_ins[i]), int(self.new.func_of_ins[j])
            for sig in self.both(i, j, f, kind, size)[:2]:
                found.append((sig, dict(proof=proof, function_old=hex(int(self.old.funcs["start"][fo])), function=hex(int(self.new.funcs["start"][fn])),
                                        site_old=hex(int(self.old.ins["at"][i])), site=hex(int(self.new.ins["at"][j])), survived=True)))
        # sites of the new exe alone, where too few functions were found in both
        have = {e["function"] for _, e in found}
        if len(have) < WANTED:
            sn = self.sites(self.new, f["new"], kind)
            if immediate:
                sn = sn[[int(i) in seeded_new or int(self.new.func_of_ins[i]) in seed_funcs_new for i in sn]] if len(sn) else sn
            else:
                sn = sn[np.isin(on.base[sn], tnew) | np.isin(sn, sorted(seeded_new))] if len(sn) else sn
                sn = sn[same_width(self.new, sn, seeded_new)] if len(sn) else sn
            for j in sn.tolist()[:CANDIDATES]:
                fn = hex(int(self.new.funcs["start"][self.new.func_of_ins[j]]))
                if fn in have:
                    continue
                for sig in self.single(self.new, j, f["new"], kind, size)[:2]:
                    found.append((sig, dict(proof="seed" if j in seeded_new else "object", function=fn, site=hex(int(self.new.ins["at"][j])), survived=False)))
        values = [f["old"], f["new"]] + f.get("before", [])
        for sig, e in self.known(self.new, f, f["new"], size):
            found.append((sig, dict(e, site=None, survived=self.right(self.old.exe, sig, size, f["old"]))))
        order = {"known": 0, "seed": 0, "object": 0, "object in one": 1, "moved": 2}
        for sig, e in found:
            e["older_builds"] = self.older(sig, size, values) if e["survived"] or self.others else 0
        found.sort(key=lambda s: (order[s[1]["proof"]], not s[1]["survived"], -s[1]["older_builds"], len(s[0])))
        return self.choose(found)

    @staticmethod
    def choose(found):
        """Up to MOST: one per function first, then a second one of the functions there are."""
        out, seen, texts = [], collections.Counter(), set()
        for again in (1, 2):
            for sig, e in found:
                text = " ".join(sig)
                if len(out) < MOST and seen[e["function"]] < again and text not in texts and (again == 1 or len(seen) < WANTED):
                    out.append((text, e))
                    texts.add(text)
                    seen[e["function"]] += 1
        return out

    def alone(self, f, types, seeds):
        """As field(), from the old exe only: what could have been made before the new build came out."""
        size = 1 if f["old"] < 0x80 else 4
        immediate = f.get("kind") == "imm"
        kind = "imm" if immediate else "disp"
        oo = self.objects[id(self.old)]
        so = self.sites(self.old, f["old"], kind)
        seeded = set(seeds.get((f["name"], "old"), []))
        if immediate:
            funcs = {int(self.old.func_of_ins[i]) for i in seeded}
            so = [i for i in so.tolist() if i in seeded or int(self.old.func_of_ins[i]) in funcs]
        else:
            so = so[np.isin(oo.base[so], types[0]) | np.isin(so, sorted(seeded))][:CANDIDATES]
            so = so[same_width(self.old, so, seeded)].tolist() if len(so) else []
        found = []
        for i in sorted(so, key=lambda i: i not in seeded)[:CANDIDATES]:
            fn = hex(int(self.old.funcs["start"][self.old.func_of_ins[i]]))
            for sig in self.single(self.old, i, f["old"], kind, size)[:2]:
                found.append((sig, dict(proof="seed" if i in seeded else "object", function=fn, older_builds=self.older(sig, size, [f["old"]] + f.get("before", [])))))
        found += self.known(self.old, f, f["old"], size)
        found.sort(key=lambda s: (-s[1]["older_builds"], s[1]["proof"] != "known", s[1]["proof"] != "seed", len(s[0])))
        return self.choose(found)

    def known(self, x, f, value, size):
        """The signatures the field already had that are right in x."""
        out = []
        for text in f["sigs"]:
            sig = text.split()
            if self.right(x.exe, sig, size, value):
                at = x.exe.hits([t for t in sig if t != "^"])[0]
                fn = x.function(at)
                out.append((sig, dict(proof="known", function=hex(int(x.funcs["start"][fn])), older_builds=self.older(sig, size, [f["old"]] + f.get("before", [])))))
        return out


def settled_before(x, sigs, size):
    """As the plugin settled it until 1.0: two signatures agreeing and none against."""
    read = [x.exe.read(s, size)[0] for s in sigs]
    read = [v for v in read if v is not None]
    return read[0] if len(read) >= 2 and len(set(read)) == 1 else None


def settle(x, sigs, size, measured):
    """(value or None) as the plugin settles it: CodeFieldSearch.Settled."""
    votes = collections.defaultdict(set)
    counts = collections.Counter()
    for s in sigs:
        toks = s.split()
        hit = x.exe.hits([t for t in toks if t != "^"])
        if len(hit) == 1:
            at = hit[0] + toks.index("^")
            v = int.from_bytes(x.exe.img[at:at + size], "little", signed=size > 1)
            votes[v].add(x.function(hit[0]))
            counts[v] += 1
    if not votes:
        return None
    ranked = sorted(votes.items(), key=lambda kv: -len(kv[1]))
    value, funcs = ranked[0]
    against = sum(len(v) for _, v in ranked[1:])
    if len(funcs) < 3 * against or counts[value] < 2 or (value != measured and len(funcs) < 2) or abs(value - measured) > 0x400:
        return None
    return value


def found_before(S, f, types):
    """The value a field of unknown old value had: what the instructions aligned with the new ones read."""
    on = S.objects[id(S.new)]
    j = S.sites(S.new, f["new"], f["kind"])
    j = j[np.isin(on.base[j], types[1]) | np.isin(j, S.seeds(S.new, f["sigs"], f["new"]))]
    to_old = np.full(len(S.new.ins), -1, np.int64)
    to_old[S.pairs.n] = S.pairs.o
    i = to_old[j]
    column = "imm" if f["kind"] == "imm" else "disp"
    votes = collections.Counter(S.old.ins[column][i[i >= 0]].tolist())
    return votes.most_common(1)[0][0] if votes else f["new"]


def strays(S, f, types):
    """Where instructions on the field's own object that read it in the old exe read another place in the new one."""
    oo, on = S.objects[id(S.old)], S.objects[id(S.new)]
    i = S.sites(S.old, f["old"], "disp")
    j = S.to_new[i]
    i, j = i[j >= 0], j[j >= 0]
    both = np.isin(oo.base[i], types[0]) & np.isin(on.base[j], types[1])
    return collections.Counter(int(v) for v in S.new.ins["disp"][j[both]] if v != f["new"])


def hold_out(S, fields, types):
    tally = collections.Counter()
    verdict = lambda f, v: "none" if v is None else "right" if v == f["new"] else "WRONG"
    for f in fields:
        size = 1 if f["old"] < 0x80 else 4
        got = S.alone(f, types[f["struct"]][:2], types[f["struct"]][2])
        was, now = verdict(f, settled_before(S.new, f["sigs"], size)), verdict(f, settle(S.new, [s for s, _ in got], size, f["old"]))
        tally["before", was] += 1
        tally["now", now] += 1
        print(f"{f['name']:38} {f['old']:#x} -> {f['new']:#x} before {was}, now {now} ({len(got)} signatures, {len({e['function'] for _, e in got})} functions)", flush=True)
    print({" ".join(k): v for k, v in tally.items()})


def rewrite(fields, made):
    """catalog/code-fields.txt with each field's line made again, the new ones after the last."""
    text = {}
    for f in fields:
        size = 1 if f["new"] < 0x80 else 4
        got = made[f["name"], f["target"]]
        if len(got) >= 2:
            text[f["name"], f["target"]] = "\t".join([f["name"], f["target"], hex(f["new"]), str(size)] + [s for s, _ in got])
    lines = [text.pop((c[0], c[1]), row) if c else row for row, c in rows_of(CATALOG)]
    with open(CATALOG, "w", encoding="utf-8", newline="\n") as out:
        out.write("\n".join(lines + list(text.values())) + "\n")


def main(argv):
    options, name = {"": []}, ""
    for a in argv:
        if a.startswith("--"):
            name = a
            options[name] = []
        elif name in ("--write", "--only", "--fields") and options[name]:
            options[""].append(a)
        else:
            options[name].append(a)
    holdout = "--holdout" in options
    old, new = options[""][:2]
    fields = parse_fields((options.get("--fields") or [FIELDS])[0], options.get("--known", []) + ([] if holdout else [CATALOG]))
    if holdout:
        fields = [f for f in fields if f["sigs"] and f["old"] is not None]
    S = Study(old, new, options.get("--others", []))
    print(f"{S.matched} functions matched, {len(fields)} fields", flush=True)
    types = {}
    for struct in dict.fromkeys(f["struct"] for f in fields):
        group = [f for f in fields if f["struct"] == struct]
        types[struct] = S.types(group, holdout)
        missing = [f for f in group if f["old"] is None]
        for f in missing:
            f["old"] = found_before(S, f, types[struct])
        if missing:
            types[struct] = S.types(group)
    if holdout:
        return hold_out(S, fields, types)
    made, evidence = {}, []
    for f in fields:
        if not f["name"].startswith(options.get("--only", [""])[0]):
            continue
        told, tnew, seeds = types[f["struct"]]
        got = S.field(f, (told, tnew), seeds)
        made[f["name"], f["target"]] = got
        lasted = {e["function"] for _, e in got if e["survived"]}
        odd = strays(S, f, (told, tnew)) if f["kind"] == "disp" else {}
        print(f"{f['name']:38} {f['old']:#x} -> {f['new']:#x} {len(got)} signatures, {len({e['function'] for _, e in got})} functions, "
              f"{len(lasted)} lasted; {dict(collections.Counter(e['proof'] for _, e in got))}" + (f"; strays {dict(odd)}" if odd else ""), flush=True)
        evidence.append(dict(name=f["name"], target=f["target"], struct=f["struct"], old=hex(f["old"]), new=hex(f["new"]),
                             signatures=[dict(signature=s, **e) for s, e in got]))
    if "--write" in options:
        rewrite([f for f in fields if (f["name"], f["target"]) in made], made)
        with open(options["--write"][0], "w", encoding="utf-8", newline="\n") as out:
            json.dump(evidence, out, indent=1)


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    main(sys.argv[1:])
