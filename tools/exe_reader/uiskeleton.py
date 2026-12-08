"""The structure of each UI panel, read out of the game's exe as a file: which named controls a panel's code builds or looks
up, in which order, with which calls, and which sub-panel functions it calls. uinames.py's `skeleton` and `skeleton-diff`
commands run this; how far it goes: docs/research/ui-skeletons.md.

A skeleton is made in four steps:
1. Every RIP-relative LEA onto a UI name (uinames.Names: snake_case layout names, CamelCase ids, `Metadata/UI` and
   `Art/2DArt` paths) is a use, in the function holding it (.pdata, chained parts folded into their parent function).
2. From each use the name's value is followed forward (registers, stack slots, 16-byte copies of a string view, short
   unconditional jumps) to the calls it is passed to, up to three, through string constructors.
3. Each callee gets a role from what it is passed across the whole exe, never from its address (they move every patch):
   `load-ui` (mostly .ui paths), `texture` (mostly Art/ paths), `set-name` (layout names into a string at the same offset of
   an element: the code names a control it made), `find-child` (layout names, result stored: a control of a loaded .ui
   looked up by name), `text` (CamelCase ids), `string` (a constructor taking every kind: followed through).
4. Panels: a root is a function that loads a .ui file or builds a lambda whose RTTI names a UI class method; a panel is
   its root and the UI functions it calls, two levels down, minus helpers that many roots share.
"""
import os, re, sys, bisect, collections, difflib, struct
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import PE, np
import capstone

sys.stdout.reconfigure(encoding="utf-8", errors="replace")

FOLLOW = 48             # instructions a name's value is followed after its LEA
CHAIN = 3               # calls a name is followed into (string constructors are passed through)
DEPTH = 2               # levels of called UI functions a panel takes in
SHARED = 6              # a UI function called by more roots than this is a helper, not part of a panel
ARGS = ("rcx", "rdx", "r8", "r9")
VOLATILE = {"rax", "rcx", "rdx", "r8", "r9", "r10", "r11"}
MOVES = {"mov", "movaps", "movups", "movdqa", "movdqu", "movq", "movapd", "movupd", "vmovaps", "vmovups", "vmovdqa",
         "vmovdqu", "vmovdqu8"}

md = capstone.Cs(capstone.CS_ARCH_X86, capstone.CS_MODE_64)
md.detail = False


def reg64(name):
    """rcx for ecx/cx/cl, r8 for r8d/r8w/r8b; xmm and others unchanged."""
    if not name:
        return name
    if name[0] == "r" and name[1:].rstrip("dwb").isdigit():
        return name.rstrip("dwb") if name[-1] in "dwb" and name[1:-1].isdigit() else name
    base = {"al": "rax", "ah": "rax", "ax": "rax", "eax": "rax", "bl": "rbx", "bh": "rbx", "bx": "rbx", "ebx": "rbx",
            "cl": "rcx", "ch": "rcx", "cx": "rcx", "ecx": "rcx", "dl": "rdx", "dh": "rdx", "dx": "rdx", "edx": "rdx",
            "sil": "rsi", "si": "rsi", "esi": "rsi", "dil": "rdi", "di": "rdi", "edi": "rdi", "bpl": "rbp", "bp": "rbp",
            "ebp": "rbp", "spl": "rsp", "sp": "rsp", "esp": "rsp"}
    return base.get(name, name)


class Code:
    """An exe's names, their LEA sites and its functions (chained .pdata parts folded into the function that owns them)."""

    def __init__(self, path, names=None):
        import uinames
        self.names = names or uinames.Names(path)
        pe = self.pe = self.names.pe
        self.img = pe.img
        t = pe.sec(".text")
        self.T0, self.T1 = t["va"], t["va"] + t["vsize"]
        F = pe.funcs()
        self.FB, self.FE = F[:, 0].astype(np.int64), F[:, 1].astype(np.int64)
        self.parent = self._chains(F)
        self.parts = collections.defaultdict(list)   # function -> [(begin, end)] of its own range and chained parts
        for b, e in zip(self.FB.tolist(), self.FE.tolist()):
            self.parts[self.parent.get(b, b)].append((b, e))
        by_rva = {it["rva"]: k for k, it in self.names.items.items() if k[0] != "class"}
        self.sites = collections.defaultdict(list)   # function -> [(lea address, register, key)]
        a = pe.np[self.T0:self.T1]
        n = len(a) - 7
        hit = np.nonzero(((a[:n] & 0xFB) == 0x48) & (a[1:n + 1] == 0x8D) & ((a[2:n + 2] & 0xC7) == 0x05))[0]
        disp = (a[hit + 3].astype(np.int64) | a[hit + 4].astype(np.int64) << 8 | a[hit + 5].astype(np.int64) << 16
                | a[hit + 6].astype(np.int64) << 24)
        disp = np.where(disp >= 1 << 31, disp - (1 << 32), disp)
        target = hit + 7 + disp + self.T0
        for tg, at in zip(target.tolist(), (hit + self.T0).tolist()):
            key = by_rva.get(tg)
            if key is None:
                continue
            f = self.func_of(at)
            if f is not None:
                rex, modrm = self.img[at], self.img[at + 2]
                reg = ((modrm >> 3) & 7) | (8 if rex & 4 else 0)
                self.sites[f].append((at, ["rax", "rcx", "rdx", "rbx", "rsp", "rbp", "rsi", "rdi", "r8", "r9", "r10",
                                           "r11", "r12", "r13", "r14", "r15"][reg], key))
        for f in self.sites:
            self.sites[f].sort()
        self._dec = {}

    def _chains(self, F):
        """{part begin: owning function begin} for .pdata rows whose unwind info is chained (UNW_FLAG_CHAININFO)."""
        img, out = self.img, {}
        for b, e, u in F.tolist():
            if u & 1 or u + 4 > len(img):
                continue
            hdr = img[u]
            if (hdr >> 3) & 4:
                codes = img[u + 2]
                at = u + 4 + 2 * ((codes + 1) & ~1)
                cb = struct.unpack_from("<I", img, at)[0]
                out[b] = cb
        # follow chains to the top
        for b in list(out):
            seen, top = 0, out[b]
            while top in out and seen < 16:
                top, seen = out[top], seen + 1
            out[b] = top
        return out

    def func_of(self, a):
        i = int(np.searchsorted(self.FB, a, side="right")) - 1
        if i >= 0 and self.FB[i] <= a < self.FE[i]:
            b = int(self.FB[i])
            return self.parent.get(b, b)
        return None

    def decode(self, f):
        """Instructions of function f, its parts in address order."""
        if f not in self._dec:
            ins = []
            for b, e in sorted(self.parts.get(f, [(f, f)])):
                ins.extend(md.disasm(self.img[b:e], b))
            self._dec[f] = ins
        return self._dec[f]


# ---------------------------------------------------------------- following a name to its calls
MEM = re.compile(r"^(?:\w+ ptr )?\[(\w+)(?: ([+-]) (0x[0-9a-f]+|\d+))?\]$")
_keys = {}


def operand_key(text):
    """A register name or ('m', base, disp) for a memory operand on a register base without index, else None; read
    from capstone's operand text (its detail mode costs ten times more)."""
    k = _keys.get(text)
    if k is None and text not in _keys:
        m = MEM.match(text)
        if m:
            d = int(m.group(3), 0) if m.group(3) else 0
            k = ("m", reg64(m.group(1)), -d if m.group(2) == "-" else d)
        elif re.match(r"^[a-z][a-z0-9]*$", text):
            k = reg64(text)
        _keys[text] = k
    return k


def operands(x):
    """(destination key, source key) of a two-operand instruction, else None."""
    ops = x.op_str
    if ", " not in ops or ops.count(", ") != 1:
        return None
    d, s_ = ops.split(", ")
    return operand_key(d), operand_key(s_)


def branch_target(x):
    try:
        return int(x.op_str, 16)
    except ValueError:
        return None


def follow(code, ins, i, reg):
    """The calls the value loaded by instruction i into reg is passed to: [(call address, callee or None, arg, rcx
    displacement or None, result stored)]."""
    taint = {reg}
    out = []
    index = None
    k, steps = i + 1, 0
    rcx_from = {}      # last definition of each argument register: ('lea', base, disp) when it was lea r, [base+disp]
    for x in ins[max(0, i - 6):i]:          # the first argument is often set before the name's LEA
        o = operands(x) if x.mnemonic in ("lea", "mov") else None
        if x.mnemonic == "call" or x.mnemonic.startswith("j"):
            rcx_from = {}
        elif o and o[0] in ARGS:
            rcx_from[o[0]] = ("lea",) + o[1][1:] if x.mnemonic == "lea" and isinstance(o[1], tuple) else None
    while k < len(ins) and steps < FOLLOW and len(out) < CHAIN:
        x = ins[k]
        steps += 1
        m = x.mnemonic
        if m == "call":
            arg = next((r for r in ARGS if r in taint), None)
            if arg is None:
                arg = next((("m", "rsp", d) for d in range(0x20, 0x60, 8) if ("m", "rsp", d) in taint), None)
                arg = "stack" if arg else None
            callee = branch_target(x)
            if arg:
                nxt = ins[k + 1] if k + 1 < len(ins) else None
                o = operands(nxt) if nxt is not None and nxt.mnemonic == "mov" else None
                stored = bool(o and isinstance(o[0], tuple) and o[1] == "rax")
                out.append((x.address, callee, arg, rcx_from.get("rcx"), stored))
                # the value may live on in the object the call built: its first argument's slot, and the result
                first = rcx_from.get("rcx")
                taint = {t for t in taint if not (isinstance(t, str) and t in VOLATILE)}
                taint.add("rax")
                if first and first[0] == "lea" and first[1] in ("rsp", "rbp"):
                    taint.add(("m", first[1], first[2]))
            else:
                taint = {t for t in taint if not (isinstance(t, str) and t in VOLATILE)}
            rcx_from = {}
            k += 1
            continue
        if m == "ret" or m == "int3":
            break
        if m == "jmp":
            t = branch_target(x)
            if t is not None and t > x.address:
                if index is None:
                    index = {y.address: n for n, y in enumerate(ins)}
                j = index.get(t)
                if j is not None and j - k < 400:
                    k = j
                    continue
            break
        o = operands(x)
        if o:
            dst, src = o
            if m == "lea":
                if dst in ARGS:
                    rcx_from[dst] = ("lea",) + src[1:] if isinstance(src, tuple) else None
                if isinstance(src, tuple) and src in taint:
                    taint.add(dst)
                else:
                    taint.discard(dst)
            elif m in MOVES:
                if dst in ARGS:
                    rcx_from[dst] = ("mov", src) if isinstance(src, str) else None
                if src in taint:
                    taint.add(dst)
                elif dst is not None:
                    taint.discard(dst)
            elif m not in ("cmp", "test") and isinstance(dst, str):
                if dst in ARGS:
                    rcx_from[dst] = None
                taint.discard(dst)
        k += 1
    return out


# ---------------------------------------------------------------- roles of the callees
def kind_of(key):
    kind, name = key
    if kind == "path":
        return "ui" if name.endswith(".ui") else "art"
    return kind


class Analysis:
    """Uses of every UI name, the role of each callee, the skeleton of each function and the panels of one exe."""

    def __init__(self, path, log=print):
        self.path = path
        self.code = Code(path)
        C = self.code
        self.uses = collections.defaultdict(list)     # function -> [(address, key, chain)]
        for f, ss in C.sites.items():
            ins = C.decode(f)
            idx = {x.address: n for n, x in enumerate(ins)}
            for at, reg, key in ss:
                if at in idx:
                    self.uses[f].append((at, key, follow(C, ins, idx[at], reg)))
        self._roles()
        self.calls = {f: self._calls(f) for f in self.uses}
        self.methods = rtti_methods(C)
        self._skeletons()
        self._panels()
        C._dec.clear()

    def _roles(self):
        """Role of each callee from the names it is passed anywhere in the exe (see the module's docstring)."""
        st = {}
        nameoff = collections.Counter()
        for f, us in self.uses.items():
            for at, key, chain in us:
                for d, (ca, callee, arg, rcx, stored) in enumerate(chain):
                    s = st.setdefault(callee, dict(k=collections.Counter(), names=collections.Counter(), stored=0,
                                                   n=0, funcs=set()))
                    s["k"][kind_of(key)] += 1
                    s["names"][key[1]] += 1
                    s["stored"] += stored
                    s["n"] += 1
                    s["funcs"].add(f)
                    if key[0] == "layout" and rcx and rcx[0] == "lea" and rcx[1] not in ("rsp", "rbp"):
                        nameoff[rcx[2]] += 1
        # the offset of an element's own name: where code most often writes a layout name into an object's string
        self.name_offset = nameoff.most_common(1)[0][0] if nameoff else None
        self.roles = {}
        for callee, s in st.items():
            n = s["n"]
            k = s["k"]
            kinds = sum(1 for v in k.values() if v >= max(3, 0.02 * n))
            if callee is None:
                role = "indirect"
            elif kinds >= 3 and n >= 100:
                role = "string"                # a string constructor, assign or destructor: followed through
            elif k["ui"] >= 0.5 * n:
                role = "load-ui"
            elif k["art"] >= 0.6 * n:
                role = "texture"
            elif k["layout"] >= 0.6 * n:
                role = "find-child" if s["stored"] >= 0.4 * n else "child"
            elif k["id"] >= 0.6 * n:
                distinct = len(s["names"]) / n
                role = "id" if distinct >= 0.6 and len(s["funcs"]) >= 3 else "style"
            else:
                role = "call"
            self.roles[callee] = role
        self.callee_stats = st
        # an id lookup is a text when its ids are ClientStrings rows: known only with the build's files snapshot beside
        # the exe (builds/<id>/files/, docs/patch-day.md section 1 step 5); the exe has ClientStrings as an enum only
        cs = b""
        files = os.path.join(os.path.dirname(os.path.abspath(self.path)), "files")
        for fn in ("data_balance_clientstrings.datc64", "data_balance_clientstrings2.datc64"):
            if os.path.exists(os.path.join(files, fn)):
                cs += open(os.path.join(files, fn), "rb").read()
        self.has_strings = bool(cs)
        if cs:
            for callee, role in self.roles.items():
                if role == "id":
                    ids = [k for k in st[callee]["names"] if (k.encode("utf-16-le") + b"\0\0") in cs]
                    if len(ids) >= 0.8 * len(st[callee]["names"]):
                        self.roles[callee] = "text"

    def role_of(self, key, chain):
        """(role, callee) of a use: the first call of its chain that is not a string helper; a layout name written into
        an object's name string is `set-name`."""
        for ca, callee, arg, rcx, stored in chain:
            if key[0] in ("layout", "id") and rcx and rcx[0] == "lea" and rcx[1] not in ("rsp", "rbp") \
                    and rcx[2] == self.name_offset:
                return "set-name", callee
            role = self.roles.get(callee, "call")
            if role == "string":
                continue
            # a callee's role holds for the kind of name it was judged on: a layout name passed to a text call is not text
            if role in self.KIND_OF_ROLE and kind_of(key) not in self.KIND_OF_ROLE[role]:
                role = "call"
            return role, callee
        return ("compare" if not chain else "string"), None

    def _calls(self, f):
        """[(address, target)] of the direct calls and tail jumps of f to the start of another function with names."""
        C = self.code
        out = []
        for x in C.decode(f):
            b0 = x.bytes[0]
            if (b0 == 0xE8 or b0 == 0xE9) and x.size == 5:
                tgt = x.address + 5 + struct.unpack_from("<i", x.bytes, 1)[0]
                if tgt != f and tgt in C.sites:
                    out.append((x.address, tgt))
        return out

    def _skeletons(self):
        """self.skel[f] = ordered [('n', address, key, role, callee) | ('f', address, function)]: names and calls to other
        UI functions, in code order, a name repeated at once (compare then assign) kept once."""
        self.skel = {}
        for f, us in self.uses.items():
            items = []
            last = None
            for at, key, chain in us:
                role, callee = self.role_of(key, chain)
                if last and last[2] == key and (last[3] in ("compare", "string") or role == last[3]):
                    items[-1] = ("n", last[1], key, role if last[3] == "compare" else last[3], callee or last[4])
                    last = items[-1]
                    continue
                items.append(("n", at, key, role, callee))
                last = items[-1]
            calls = [("f", a, g) for a, g in self.calls[f] if self.is_ui(g)]
            self.skel[f] = sorted(items + calls, key=lambda x: x[1])

    UI_ROLES = {"load-ui", "texture", "set-name", "find-child", "child", "text", "id"}
    CONTROL_ROLES = {"set-name", "find-child", "child"}
    EVIDENCE = {"set-name", "load-ui", "texture", "text", "id"}
    KIND_OF_ROLE = {"load-ui": {"ui"}, "texture": {"art", "id"}, "text": {"id"}, "id": {"id"}, "style": {"id"}}

    def is_ui(self, f):
        """A function that uses at least one name in a UI way (not only engine ids passed to script registration)."""
        return any(self.role_of(key, chain)[0] in self.UI_ROLES or key[0] in ("layout", "path")
                   for _, key, chain in self.uses.get(f, ()))

    def ui_names(self, f, roles=None):
        return [x[2] for x in self.skel.get(f, ()) if x[0] == "n" and (roles is None or x[3] in roles)]

    def is_control(self, item):
        """A skeleton name that names a control: a snake_case name not passed as a style or text id, or a CamelCase id
        passed where control names go (`NPCBuyWindow`)."""
        _, _, key, role, _ = item
        return (key[0] == "layout" and role not in ("style", "text", "id", "texture")) or \
            (key[0] == "id" and role in self.CONTROL_ROLES)

    def n_controls(self, f):
        return len({x[2] for x in self.skel.get(f, ()) if x[0] == "n" and self.is_control(x)})

    # ------------------------------------------------------------ panels
    def _ctors(self):
        """{function: vtable} for UI functions that store a vtable at offset 0 of `this` (the object passed in rcx): the
        constructors. The vtable stored last is the most derived class's."""
        C, img = self.code, self.code.img
        rd = C.pe.sec(".rdata")
        R0, R1 = rd["va"], rd["va"] + rd["vsize"]
        base = C.pe.imagebase
        out = {}
        for f in self.skel:
            ins = C.decode(f)
            this = {"rcx"}
            pend = {}
            vt = None
            for k, x in enumerate(ins):
                m = x.mnemonic
                if m == "lea" and x.size == 7 and x.bytes[1] == 0x8D and (x.bytes[2] & 0xC7) == 0x05:
                    t = x.address + 7 + struct.unpack_from("<i", x.bytes, 3)[0]
                    d = reg64(x.op_str.split(",")[0])
                    if R0 <= t < R1 and C.T0 <= struct.unpack_from("<Q", img, t)[0] - base < C.T1:
                        pend[d] = t
                    else:
                        pend.pop(d, None)
                    continue
                if m != "mov":
                    continue
                o = operands(x)
                if not o:
                    continue
                d, s_ = o
                if k < 40 and s_ in this and isinstance(d, str):
                    this.add(d)
                elif isinstance(d, tuple) and d[2] == 0 and d[1] in this and s_ in pend:
                    vt = pend[s_]
                elif isinstance(d, str):
                    pend.pop(d, None)
            if vt is not None:
                out[f] = vt
        return out

    def vtable_methods(self, vt):
        C, img, base = self.code, self.code.img, self.code.pe.imagebase
        out = []
        for i in range(400):
            t = struct.unpack_from("<Q", img, vt + 8 * i)[0] - base
            if not C.T0 <= t < C.T1 or (i and lea_sites(C, vt + 8 * i)):
                break
            out.append(t)
        return out

    def _panels(self):
        """A panel is a class: its constructors (UI functions that store a vtable in `this`), the UI methods of that
        vtable, and the UI functions those call DEPTH levels down, without helpers that many panels call and without other
        panels' constructors (sub-panels). Functions that load a .ui file or build a lambda of a named UI method, and that
        no panel holds, are panels of their own, and so is any other function with 4+ control names."""
        S = self.skel
        ctors = self._ctors()
        self.vtables = collections.defaultdict(list)
        for f, vt in ctors.items():
            self.vtables[vt].append(f)
        self.ctor_root = {}
        roots = {}
        for vt, fs in self.vtables.items():
            r = min(fs)
            meth = [g for g in self.vtable_methods(vt) if g in S]
            roots[r] = sorted(fs) + [g for g in meth if g not in fs]
            for f in fs:
                self.ctor_root[f] = r
        is_root_call = set(self.ctor_root)

        def grow(r, start):
            seen = {g: 0 for g in start}
            frontier = list(start)
            for d in range(DEPTH):
                nxt = []
                for g in frontier:
                    for x in S.get(g, ()):
                        if x[0] == "f" and x[2] not in seen and x[2] not in is_root_call:
                            seen[x[2]] = d + 1
                            nxt.append(x[2])
                frontier = nxt
            return seen

        reach = {r: grow(r, start) for r, start in roots.items()}
        own = {r: set(self.vtables[ctors[r]]) if r in ctors else {r} for r in roots}
        used_by = collections.Counter(g for r in reach for g in reach[r] if g not in own[r])
        self.helpers = {g for g, c in used_by.items() if c > SHARED}
        inside = {g for r in reach for g in reach[r] if g not in self.helpers}
        for f, items in S.items():
            if f in inside or f in self.helpers:
                continue
            if any(x[0] == "n" and x[3] == "load-ui" for x in items) or f in self.methods \
                    or self.n_controls(f) >= 4:
                reach[f] = grow(f, [f])
                roots[f] = [f]
                own[f] = {f}
        # functions left out (reached deeper, or through a virtual call) join the panels of their nearest callers that
        # are in one, when few panels call them; else, with two control names or more, they are panels of their own
        inside = {g for r in reach for g in reach[r] if g not in self.helpers}
        callers = collections.defaultdict(set)
        for f, items in S.items():
            for x in items:
                if x[0] == "f":
                    callers[x[2]].add(f)
        owner = collections.defaultdict(set)
        for r in reach:
            for g in reach[r]:
                if g not in self.helpers:
                    owner[g].add(r)
        for f in S:
            if f in inside or f in self.helpers or not self.ui_names(f):
                continue
            up, level, found = {f}, 0, set()
            while up and not found and level < 3:
                up = {c for u in up for c in callers[u]} - {f}
                found = {r for c in up for r in owner.get(c, ())}
                level += 1
            if found and len(found) <= SHARED:
                for r in found:
                    reach[r][f] = DEPTH + level
            elif self.n_controls(f) >= 2:
                reach[f] = grow(f, [f])
                roots[f] = [f]
                own[f] = {f}
        self.panels = {}
        self.depth = {}
        for r in reach:
            members = [g for g in reach[r] if g in own[r] or g not in self.helpers]
            members = [g for g in members if self.ui_names(g)] or [r]
            self.panels[r] = sorted(members, key=lambda g: (reach[r][g], g))
            self.depth[r] = reach[r]
        # a panel shows itself as UI: it loads a .ui file or a texture, finds or names a control, sets a text id, or
        # RTTI names one of its methods; the rest (particle and material parameter parsers) is the engine's
        self.not_ui = {r for r in self.panels if not any(
            g in self.methods or any(x[0] == "n" and x[3] in self.EVIDENCE for x in S.get(g, ())) for g in self.panels[r])}
        for r in self.not_ui:
            del self.panels[r]
        self.start = roots
        self.root_vtable = {self.ctor_root[f]: vt for f, vt in ctors.items()}
        self.global_count = collections.Counter(k for f in S for k in set(self.ui_names(f)))

    def panel_items(self, r):
        """The name items of a panel in tree order: each start function (constructors, vtable methods), its names and,
        where it calls a member function, that function's names."""
        out, seen = [], set()
        members = set(self.panels[r])

        def walk(f, depth):
            if f in seen:
                return
            seen.add(f)
            for x in self.skel.get(f, ()):
                if x[0] == "n":
                    out.append(x)
                elif x[2] in members and depth < DEPTH + 3:
                    walk(x[2], depth + 1)
        for f in self.panels[r]:
            walk(f, 0)
        return out

    def panel_names(self, r):
        return [x[2] for x in self.panel_items(r)]

    def panel_controls(self, r):
        return {x[2][1] for x in self.panel_items(r) if self.is_control(x)}

    def panel_class(self, r):
        """The UI class the RTTI of its members' lambdas names, when one does."""
        # a template method's lambda (ComboBox::SetSelectedByData<>) is inlined into whoever uses the widget: not its class
        cls = collections.Counter(self.methods[g].split("::")[0] for g in self.panels[r]
                                  if g in self.methods and not self.methods[g].endswith("<>"))
        return cls.most_common(1)[0][0] if cls else None

    def panel_title(self, r):
        """The UI class RTTI names, the .ui file it loads, and its most distinctive control names (the rarest in the exe)."""
        parts = []
        cls = self.panel_class(r)
        if cls:
            parts.append(cls)
        ui = [k[1] for k in self.panel_names(r) if kind_of(k) == "ui"]
        if ui:
            parts.append(ui[0].replace("Metadata/UI/", ""))
        lay = [x[2] for x in self.panel_items(r) if self.is_control(x)]
        lay = sorted(dict.fromkeys(lay), key=lambda k: (self.global_count[k], -len(k[1])))
        if not lay:     # a panel drawn from textures and text alone: its rarest of those
            lay = sorted(dict.fromkeys(x[2] for x in self.panel_items(r) if x[3] not in ("style", "string", "compare")),
                         key=lambda k: (self.global_count[k], -len(k[1])))
        if lay or not parts:
            parts.append(", ".join(short_name(k) for k in lay[:3]) or "(no names)")
        return " | ".join(parts)

    def code_vtable(self, r):
        return self.root_vtable.get(r)

    def root_of(self, g):
        """The panel g is the constructor or root of, else None."""
        g = self.ctor_root.get(g, g)
        return g if g in self.panels else None

    def subpanels(self, r):
        """Other panels whose constructor or root a member of r calls, in call order."""
        out = []
        for f in self.panels[r]:
            for x in self.skel.get(f, ()):
                if x[0] == "f":
                    q = self.root_of(x[2])
                    if q is not None and q != r and q not in out:
                        out.append(q)
        return out

    def substantive(self, r):
        """Worth listing: two control names, or a .ui file, or two names of any kind but style ids (a panel drawn from
        textures alone, as the Archon of Corruption's was)."""
        return len(self.panel_controls(r)) >= 2 or len(self.signature(r)) >= 2 or \
            any(kind_of(k) == "ui" for k in self.panel_names(r))

    def parents(self, r):
        """Panels whose members call r's constructor or root."""
        own = {f for f, q in self.ctor_root.items() if q == r} | {r}
        return [q for q in self.panels if q != r and any(x[0] == "f" and x[2] in own
                                                          for g in self.panels[q] for x in self.skel.get(g, ()))]

    def signature(self, r):
        """What a panel is recognised by across builds: its names (controls, .ui files, textures, text ids)."""
        return {x[2] for x in self.panel_items(r) if x[3] != "style"}


# ---------------------------------------------------------------- report
def short_name(key):
    kind, name = key
    if kind == "path" and name.startswith("Art/2DArt/UIImages/"):
        return "Art/.../" + "/".join(name.split("/")[-2:])
    return name


def role_legend(A, P):
    P("Roles: what each call a name is passed to does, judged from every name passed to it in this exe (the")
    P("callee's address, then the commonest names it gets). `set-name`: the code names a control it made (writes the")
    P(f"name into the element's own name string, element+{A.name_offset:#x}); `compare`: the name is only compared with an")
    P("element's name; `string`: only string helpers were seen; `id`: a lookup by many distinct CamelCase ids (buffs,")
    P("sounds, panels; its examples say which table); `text`: such a lookup whose ids are ClientStrings rows, told apart only when the build's files")
    P("snapshot is beside the exe" + ("" if A.has_strings else " (it is not here: every text call reads `id`)") + ";")
    P("`style`: few ids used again and again (fonts, colours, sizes, UI sounds).")
    by_role = collections.defaultdict(list)
    for callee, role in A.roles.items():
        if callee is not None:
            by_role[role].append((A.callee_stats[callee]["n"], callee))
    for role in ("load-ui", "find-child", "child", "texture", "text", "id", "style", "string"):
        top = sorted(by_role.get(role, ()), reverse=True)[:6]
        for n, c in top:
            ex = ", ".join(short_name(("path" if "/" in k else "x", k)) for k, _ in
                           A.callee_stats[c]["names"].most_common(3))
            P(f"- `{role}` {c:#x}: {n} names ({ex})")
    P("")


def render_function(A, f, P, indent, members, depth, seen, show_style=False):
    pad = "  " * indent
    tag = []
    if f in A.ctor_root:
        tag.append("constructor")
    if f in A.methods:
        tag.append(A.methods[f])
    P(f"{pad}- func {f:#x}" + (f" ({', '.join(tag)})" if tag else ""))
    seen.add(f)
    styles = []
    for x in A.skel.get(f, ()):
        if x[0] == "f":
            q = A.root_of(x[2])
            if q is not None and q not in members:
                P(f"{pad}  - sub-panel {q:#x}: {A.panel_title(q)}")
            elif x[2] in seen and x[2] in members:
                P(f"{pad}  - func {x[2]:#x} again")
            elif x[2] in members and depth < DEPTH + 3:
                render_function(A, x[2], P, indent + 1, members, depth + 1, seen, show_style)
            continue
        _, at, key, role, callee = x
        if role == "style" and not show_style:
            styles.append(key[1])
            continue
        mark = "" if not A.is_control(x) else " *"
        P(f"{pad}  - {short_name(key)}{mark}  `{role}`" + (f" {callee:#x}" if callee else ""))
    if styles:
        P(f"{pad}  - style ids ({len(styles)}): " + ", ".join(dict.fromkeys(styles)))


def render_panel(A, r, P, level="###"):
    members = set(A.panels[r])
    n_ctl = len(A.panel_controls(r))
    P(f"{level} {A.panel_title(r)}")
    P(f"root {r:#x}; {len(members)} function(s); {n_ctl} control name(s)"
      + (f"; vtable {A.code_vtable(r):#x}" if A.code_vtable(r) else ""))
    seen = set()
    for f in A.panels[r]:
        if f not in seen:
            render_function(A, f, P, 0, members, 0, seen)
    up = A.parents(r)
    if up:
        P("called from: " + "; ".join(f"{q:#x} {A.panel_title(q)}" for q in up[:6]) + (" ..." if len(up) > 6 else ""))
    subs = A.subpanels(r)
    if subs:
        P("sub-panels: " + "; ".join(f"{q:#x} {A.panel_title(q)}" for q in subs))
    P("")


def skeleton(exe, outdir):
    """skeleton.md: the role legend, then every panel with 2+ control names, the largest first."""
    os.makedirs(outdir, exist_ok=True)
    A = Analysis(exe)
    lines = []
    P = lines.append
    P(f"# UI skeletons of {exe}")
    P(f"{len(A.panels)} panels ({len(A.vtables)} classes found by their constructors, {len(A.methods)} functions named by "
      f"the RTTI of their lambdas), {len(A.helpers)} helper functions left out of every panel, {len(A.not_ui)} groups with no UI "
      f"evidence (engine parameter parsers) left out. `*` marks a control name.")
    P("")
    role_legend(A, P)
    order = sorted(A.panels, key=lambda r: (-len(A.panel_controls(r)), r))
    P("## Panels")
    small = 0
    for r in order:
        if not A.substantive(r):
            small += 1
            continue
        render_panel(A, r, P)
    P(f"({small} panels with fewer than two names besides style ids left out.)")
    with open(os.path.join(outdir, "skeleton.md"), "w", encoding="utf-8") as fh:
        fh.write("\n".join(lines) + "\n")
    print(f"{len(A.panels)} panels, {len(lines)} lines -> {os.path.join(outdir, 'skeleton.md')}")
    return A


# ---------------------------------------------------------------- diff
def match_panels(old, new):
    """{old root: new root}: panels paired by their names, rarest names weighing most (a name in one panel of each exe pins
    them); the best pair first, a pair needs a weighted share of 0.3."""
    sig_o = {r: old.signature(r) for r in old.panels}
    sig_n = {r: new.signature(r) for r in new.panels}
    df = collections.Counter(k for s in list(sig_o.values()) + list(sig_n.values()) for k in s)
    idx = collections.defaultdict(set)
    for r, s in sig_n.items():
        for k in s:
            idx[k].add(r)
    cands = []
    for r, s in sig_o.items():
        if not s:
            continue
        hits = collections.Counter()
        for k in s:
            for q in idx.get(k, ()):
                hits[q] += 1.0 / df[k]
        wo = sum(1.0 / df[k] for k in s)
        for q, w in hits.items():
            wn = sum(1.0 / df[k] for k in sig_n[q])
            score = w / (wo + wn - w)
            if score >= 0.3:
                # twins (two window frames drawn from the same textures) are told apart by their names' order and by
                # the panels they build
                seq = difflib.SequenceMatcher(None, ordered(old, r), ordered(new, q), autojunk=False).ratio()
                subs = len({k for x in old.subpanels(r) for k in sig_o.get(x, ())} ^
                           {k for x in new.subpanels(q) for k in sig_n.get(x, ())})
                cands.append((score + 0.2 * seq - 0.01 * min(subs, 10), r, q))
    cands.sort(reverse=True)
    out, used = {}, set()
    for score, r, q in cands:
        if r not in out and q not in used:
            out[r] = q
            used.add(q)
    return out


def ordered(A, r):
    return [x[2] for x in A.panel_items(r) if x[3] != "style"]


def diff(old_exe, new_exe, outdir):
    os.makedirs(outdir, exist_ok=True)
    old, new = Analysis(old_exe), Analysis(new_exe)
    pairs = match_panels(old, new)
    back = {q: r for r, q in pairs.items()}
    lines = []
    P = lines.append
    tag = lambda p: os.path.basename(os.path.dirname(p)) or p
    big = lambda A, r: A.substantive(r)
    added = [q for q in new.panels if q not in back and big(new, q)]
    removed = [r for r in old.panels if r not in pairs and big(old, r)]
    changed = []
    for r, q in pairs.items():
        a, b = ordered(old, r), ordered(new, q)
        sa, sb = set(a), set(b)
        plus = [k for k in dict.fromkeys(b) if k not in sa]
        minus = [k for k in dict.fromkeys(a) if k not in sb]
        ca = [k for k in dict.fromkeys(a) if k in sb]
        cb = [k for k in dict.fromkeys(b) if k in sa]
        sm = difflib.SequenceMatcher(None, ca, cb, autojunk=False)
        kept = {ca[i] for blk in sm.get_matching_blocks() for i in range(blk.a, blk.a + blk.size)}
        moved = [k for k in ca if k not in kept]
        so = {pairs.get(x) for x in old.subpanels(r)}
        sn = set(new.subpanels(q))
        sub_plus = [x for x in new.subpanels(q) if x not in so]
        sub_minus = [x for x in old.subpanels(r) if pairs.get(x) not in sn]
        if plus or minus or moved or sub_plus or sub_minus:
            changed.append((len(plus) + len(minus) + len(moved) + len(sub_plus) + len(sub_minus), r, q, plus, minus,
                            moved, sub_plus, sub_minus))
    changed.sort(key=lambda c: (-c[0], c[1]))
    P(f"# UI skeletons: {tag(old_exe)} -> {tag(new_exe)}")
    P(f"old {len(old.panels)} panels, new {len(new.panels)}; {len(pairs)} paired by their names; "
      f"{len(added)} new, {len(removed)} gone, {len(changed)} changed (panels with fewer than two names besides style ids "
      f"are not listed as new or gone). `*` marks a control name.")
    P("")
    P(f"## 1. New panels: {len(added)}")
    for q in sorted(added, key=lambda q: (-len(new.panel_controls(q)), q)):
        render_panel(new, q, P)
    P(f"## 2. Gone panels: {len(removed)}")
    for r in sorted(removed, key=lambda r: (-len(old.panel_controls(r)), r)):
        P(f"- {r:#x} {old.panel_title(r)} ({len(old.panel_controls(r))} control names)")
    P("")
    P(f"## 3. Changed panels: {len(changed)}")
    P("Names added and removed in the panel's tree order, names whose order changed, sub-panels added and removed; the new "
      "exe's addresses.")
    P("")
    for n, r, q, plus, minus, moved, sub_plus, sub_minus in changed:
        P(f"### {new.panel_title(q)}")
        P(f"old {r:#x} -> new {q:#x}")
        mark = lambda A, k: short_name(k) + (" *" if any(A.is_control(x) for x in A.panel_items(q if A is new else r)
                                                          if x[2] == k) else "")
        if plus:
            P("- added: " + ", ".join(mark(new, k) for k in plus))
        if minus:
            P("- removed: " + ", ".join(mark(old, k) for k in minus))
        if moved:
            P("- moved: " + ", ".join(short_name(k) for k in moved))
        if sub_plus:
            P("- sub-panels added: " + "; ".join(f"{x:#x} {new.panel_title(x)}" for x in sub_plus))
        if sub_minus:
            P("- sub-panels removed: " + "; ".join(f"{x:#x} {old.panel_title(x)}" for x in sub_minus))
        P("")
    with open(os.path.join(outdir, "skeleton-report.md"), "w", encoding="utf-8") as fh:
        fh.write("\n".join(lines) + "\n")
    print(f"{len(added)} new, {len(removed)} gone, {len(changed)} changed panels; {len(lines)} lines -> "
          f"{os.path.join(outdir, 'skeleton-report.md')}")


# ---------------------------------------------------------------- functions named by RTTI
NAMESPACES = {"InGame", "PreGame", "Common", "Login", "Console", "Gamepad", "ItemControls", "Standard"}


def lambda_method(text):
    """'Class::Method' of a lambda's RTTI name (`.?AV<lambda_4>@?CM@??OnPostControllerEvent@ActionBindingDisplay@Gamepad@
    InGame@Controls@UI@@...`), or None; `??0` is the constructor; Detail::Register<Class> lambdas are the control factory."""
    if "<lambda" not in text or "Controls@UI@@" not in text or "$Register@" in text:
        return None
    m = re.search(r"\?\?(\?\$)?(0|1|[A-Za-z_]\w*)@", text)
    head = text[:text.index("Controls@UI@@")].split("@")
    cls = [x for x in head if x and x not in NAMESPACES and re.match(r"^[A-Za-z_]\w*$", x)]
    if not m or not cls:
        return None
    meth = {"0": "ctor", "1": "dtor"}.get(m.group(2), m.group(2))
    return f"{cls[-1]}::{meth}" + ("<>" if m.group(1) else "")


def rtti_methods(C):
    """{function: 'Class::Method'} for the functions that build a std::function from a lambda of a UI class's method.
    The lambda's RTTI type descriptor is loaded by its std::function's target_type (`lea rax, td; ret`), whose address is
    the fourth slot of that std::function's vtable, which the method loads to build it."""
    img, pe = C.img, C.pe
    rd = pe.sec(".rdata")
    R0, R1 = rd["va"], rd["va"] + rd["vsize"]
    out = {}
    for s in pe.sections:
        if s["name"] not in (".data", ".rdata"):
            continue
        lo = s["va"]
        data = img[lo:lo + s["vsize"]]
        for m in re.finditer(rb"\.\?AV<lambda[!-~]{3,600}", data):
            label = lambda_method(m.group().decode("ascii"))
            if not label:
                continue
            for site in lea_sites(C, lo + m.start() - 0x10):
                if img[site + 7] != 0xC3:
                    continue
                q = struct.pack("<Q", pe.imagebase + site)
                p = img.find(q, R0, R1)
                while p != -1:
                    for j in range(1, 8):
                        hits = lea_sites(C, p - 8 * j)
                        if hits:
                            for h in hits:
                                f = C.func_of(h)
                                if f is not None:
                                    out.setdefault(f, label)
                            break
                    p = img.find(q, p + 1, R1)
    return out


def lea_sites(C, target):
    if not hasattr(C, "_lea"):
        a = C.pe.np[C.T0:C.T1]
        n = len(a) - 7
        hit = np.nonzero(((a[:n] & 0xFB) == 0x48) & (a[1:n + 1] == 0x8D) & ((a[2:n + 2] & 0xC7) == 0x05))[0]
        disp = (a[hit + 3].astype(np.int64) | a[hit + 4].astype(np.int64) << 8 | a[hit + 5].astype(np.int64) << 16
                | a[hit + 6].astype(np.int64) << 24)
        disp = np.where(disp >= 1 << 31, disp - (1 << 32), disp)
        tg = hit + 7 + disp + C.T0
        order = np.argsort(tg)
        C._lea = (tg[order], (hit + C.T0)[order])
    tg, at = C._lea
    lo, hi = np.searchsorted(tg, target), np.searchsorted(tg, target, side="right")
    return at[lo:hi].tolist()
