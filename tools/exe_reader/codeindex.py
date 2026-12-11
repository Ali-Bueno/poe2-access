"""Every instruction of an exe as arrays, with where each base register came from; durable.py's groundwork.

Each function is read once, in order, following which value every register holds (an "origin": an argument, what a call
returned, a global, a member loaded from another origin). Two instructions with one origin read the same object, which is
what lets a field be told from another struct's at the same displacement. Approximate on purpose: at a join whose paths
disagree the register becomes unknown. Cached in the folder POE2_INDEX names (default: the temp folder), about a minute per exe.
"""
import multiprocessing, os, pickle, re, sys, tempfile, zlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from signatures import Exe, operands, md, np
from funcmatch import Build, REG, reg_kind

# Origin kinds. VAL holds the argument's number, the call's target, the global's address, the displacement or the place.
UNKNOWN, ARG, RET, GLOBAL, GLOBAL_ADDRESS, LOAD, LEA, VIRTUAL = range(8)
ROOTED = (RET, GLOBAL, GLOBAL_ADDRESS)
MAX_DEPTH = 4
PASSES = 3              # over a function with loops, until the registers' origins at its labels settle
LEAF_MIN = 1
CHUNK = 400

NAMES = ["rax", "rcx", "rdx", "rbx", "rsp", "rbp", "rsi", "rdi"] + [f"r{i}" for i in range(8, 16)]
WHOLE = {n: i for i, n in enumerate(NAMES)}
GPR = dict(WHOLE)
for i, n in enumerate(NAMES[:8]):
    GPR["e" + n[1:]] = GPR[n[1:]] = i
for i, n in enumerate("acdb"):
    GPR[n + "l"] = GPR[n + "h"] = i
for i, n in ((4, "spl"), (5, "bpl"), (6, "sil"), (7, "dil")):
    GPR[n] = i
for i in range(8, 16):
    for s in "dwb":
        GPR[f"r{i}{s}"] = i
RAX, RCX, RDX, RSP = 0, 1, 2, 4
VOLATILE = (0, 1, 2, 8, 9, 10, 11)
ARGS = (1, 2, 8, 9)
READS_ONLY = {"cmp", "test", "push", "jmp", "ucomiss", "comiss", "ucomisd", "comisd", "bt", "nop", "ret", "int3", "prefetcht0"}
IMPLICIT = {"div": (0, 2), "idiv": (0, 2), "mul": (0, 2), "cdq": (2,), "cqo": (2,), "cdqe": (0,), "cwde": (0,), "cbw": (0,),
            "cpuid": (0, 1, 2, 3), "rdtsc": (0, 2), "cmpxchg": (0,), "xgetbv": (0, 2)}
MEM = re.compile(r"\[([^\]]+)\]")


def _origins(ins, entry_args):
    """(node of each instruction's memory base or -1, {call index: the four argument registers' nodes}, nodes)."""
    nodes, known = [], {}

    def node(kind, val, parent=-1):
        key = (kind, val, parent)
        if key not in known:
            known[key] = len(nodes)
            nodes.append((kind, val, parent, 0 if parent < 0 else nodes[parent][3] + 1))
        return known[key]

    start, end = ins[0].address, ins[-1].address + ins[-1].size
    split = []
    for x in ins:
        ops = x.op_str
        mem = MEM.search(ops) if "[" in ops else None
        base = None
        if mem:
            parts = mem.group(1).split(" ")
            b = parts[0]
            base = (WHOLE.get(b, -1 if b == "rip" else -2), len(parts) > 1 and parts[-2] in "+-" and not parts[-1].startswith("0x")
                    and not parts[-1].isdigit() or any("*" in p for p in parts) or (len(parts) >= 5))
        jump = x.mnemonic[0] == "j" or x.mnemonic.startswith("loop")
        target = None
        if (jump or x.mnemonic == "call") and ops.startswith("0x"):
            target = int(ops, 16)
        first, _, rest = ops.partition(", ")
        split.append((x.mnemonic, first, rest, base, x.disp if mem else 0, jump, target, x.address, x.size))
    labels = {t[6] for t in split if t[5] and t[6] is not None and start <= t[6] < end}
    bases, calls = [], {}
    entry = [node(ARG, ARGS.index(r)) if entry_args and r in ARGS else node(UNKNOWN, (start << 5) | r) for r in range(16)]
    loops = {}                              # label -> states that jump back to it, as the pass before left them
    for _ in range(PASSES):
        state, dead, switch = list(entry), False, None
        bases, calls, forward, back = [], {}, {}, {}
        for k, (mn, first, rest, base, disp, jump, target, addr, size) in enumerate(split):
            if addr in labels:
                here = ([] if dead else [state]) + forward.get(addr, []) + loops.get(addr, [])
                if here:
                    state = [here[0][r] if all(s[r] == here[0][r] for s in here) else node(UNKNOWN, (addr << 5) | r) for r in range(16)]
                dead = False
            elif dead:
                state = list(switch or entry)
                dead = False
            b = -1
            if base is not None and base[0] >= 0:
                b = state[base[0]]
            bases.append(b)
            if mn == "call":
                calls[k] = (state[1], state[2], state[8], state[9])
                for r in VOLATILE:
                    state[r] = node(UNKNOWN, (addr << 5) | r)
                if target is not None:
                    state[RAX] = node(RET, target)
                elif b >= 0 and nodes[b][3] < MAX_DEPTH:
                    state[RAX] = node(VIRTUAL, disp, b)
                continue
            if jump:
                if target is not None and start <= target < end:
                    states = (forward if target > addr else back).setdefault(target, [])
                    if state not in states and len(states) < 24:
                        states.append(list(state))
                elif mn == "jmp":
                    if target is not None:
                        calls[k] = (state[1], state[2], state[8], state[9])
                    else:
                        switch = list(state)
                dead = mn == "jmp"
                continue
            if mn == "ret" or mn == "int3":
                dead = True
                continue
            for r in IMPLICIT.get(mn, ()):
                state[r] = node(UNKNOWN, (addr << 5) | r)
            if mn.startswith("rep"):
                for r in (0, 1, 6, 7):
                    state[r] = node(UNKNOWN, (addr << 5) | r)
            r = GPR.get(first)
            if r is None or mn in READS_ONLY or mn.startswith("cmp") and mn != "cmpxchg":
                continue
            made = None
            if mn == "mov":
                if rest in WHOLE and first in WHOLE:
                    made = state[WHOLE[rest]]
                elif base is not None and "qword" in rest and first in WHOLE:
                    if base[0] == -1:
                        made = node(GLOBAL, addr + size + disp)
                    elif base[0] >= 0 and base[0] != RSP and not base[1] and nodes[b][3] < MAX_DEPTH:
                        made = node(LOAD, disp, b)
            elif mn == "lea" and base is not None and first in WHOLE:
                if base[0] == -1:
                    made = node(GLOBAL_ADDRESS, addr + size + disp)
                elif base[0] >= 0 and not base[1] and nodes[b][3] < MAX_DEPTH:
                    made = node(LEA, disp, b) if disp else b
            elif mn in ("add", "sub") and first in WHOLE and rest.startswith("0x") and nodes[state[r]][3] < MAX_DEPTH and r != RSP:
                made = node(LEA, int(rest, 16) * (1 if mn == "add" else -1), state[r])
            state[r] = made if made is not None else node(UNKNOWN, (addr << 5) | r)
            if mn == "xchg" and rest in GPR:
                state[GPR[rest]] = node(UNKNOWN, (addr << 5) | 31)
        if back == loops:
            break
        loops = back
    return bases, calls, nodes


def _functions(x):
    """Every function's [start, end): the .pdata rows and the leaves between them; and whether its entry is a real one."""
    out, img = [], x.img
    F = x.pe.funcs()
    chained = {}
    rows = [(int(b), int(e), int(u)) for b, e, u in F if x.T0 <= b < x.T1]
    at = x.T0
    for b, e, u in rows + [(x.T1, x.T1, 0)]:
        p = at
        while p < b:                        # leaves: 16-aligned starts after padding
            while p < b and img[p] == 0xCC:
                p += 1
            if p >= b:
                break
            q = img.find(b"\xcc\xcc", p, b)
            q = b if q < 0 else q
            if q - p >= LEAF_MIN and q - p < 0x4000:
                out.append((p, q, True))
            p = q + 1
        if e > b:
            out.append((b, e, not (img[u] >> 3) & 4 if 0 < u < len(img) else True))
        at = max(at, e)
    return out


_X = _B = None


def _start(path):
    global _X, _B
    _X = Exe(path)
    _B = Build(_X)


def _chunk(funcs):
    """Arrays of one run of functions."""
    rows, sizes, nodes, callrows, node_base = [], [], [], [], 0
    ncount = []
    for f0, f1, entry in funcs:
        ins = _X.decode((f0, f1))
        sizes.append(len(ins))
        if not ins:
            ncount.append(0)
            continue
        bases, calls, made = _origins(ins, entry)
        for k, x in enumerate(ins):
            token = _B.token(x)
            exact = zlib.crc32(token.encode()) | (len(token) & 0xFF) << 32
            shape = REG.sub(reg_kind, token)
            shape = zlib.crc32(shape.encode()) | (len(shape) & 0xFF) << 32
            disp, imm = operands(x)
            target = 0
            if "rip" in x.op_str and disp:
                target = x.address + x.size + x.disp
            elif x.mnemonic[0] in "jc" and x.op_str.startswith("0x"):
                target = int(x.op_str, 16)
            rows.append((x.address, x.size, disp[0] if disp else 0, disp[1] if disp else 0, imm[0] if imm else 0, imm[1] if imm else 0,
                         x.disp if disp else 0, _imm(x, imm), exact, shape,
                         target & 0xFFFFFFFF, bases[k] + node_base if bases[k] >= 0 else -1))
        first = len(rows) - len(ins)
        for k, a in calls.items():
            callrows.append((first + k,) + tuple(v + node_base for v in a))
        for kind, val, parent, _ in made:
            nodes.append((kind, (val + (1 << 63)) % (1 << 64) - (1 << 63), parent + node_base if parent >= 0 else -1))
        ncount.append(len(made))
        node_base += len(made)
    I = np.array(rows, dtype=INSTR)
    C = np.array(callrows, dtype=CALL)
    N = np.array(nodes, dtype=NODE)
    return I, np.array(sizes, dtype=np.int32), C, N, np.array(ncount, dtype=np.int32)


def _imm(x, imm):
    if not imm:
        return 0
    return int.from_bytes(x.bytes[imm[0]:imm[0] + imm[1]], "little", signed=imm[1] > 1) if imm[1] <= 4 else 0


INSTR = np.dtype([("at", "<u4"), ("size", "u1"), ("dispat", "u1"), ("dispsize", "u1"), ("immat", "u1"), ("immsize", "u1"),
                  ("disp", "<i8"), ("imm", "<i4"), ("exact", "<u8"), ("shape", "<u8"), ("target", "<u4"), ("base", "<i4")])
CALL = np.dtype([("ins", "<i4"), ("a0", "<i4"), ("a1", "<i4"), ("a2", "<i4"), ("a3", "<i4")])
NODE = np.dtype([("kind", "u1"), ("val", "<i8"), ("parent", "<i4")])


class Columns:
    """A structured array as one contiguous array per field, which numpy searches many times faster."""

    def __init__(self, columns):
        self.columns = columns

    def __getitem__(self, what):
        return self.columns[what] if isinstance(what, str) else Columns({k: v[what] for k, v in self.columns.items()})

    def __len__(self):
        return len(self.columns["at"])


class Index:
    """ins: instructions; first: each function's first instruction; funcs: [start, end, entry]; calls; nodes (origins)."""

    def __init__(self, path):
        self.path = path
        cache = os.path.join(os.environ.get("POE2_INDEX") or tempfile.gettempdir(),
                             f"codeindex-{os.path.basename(os.path.dirname(path))}.pickle")
        if not os.path.exists(cache):
            self._make(cache)
        with open(cache, "rb") as f:
            ins, self.first, self.funcs, self.calls, self.nodes, self.node_func = pickle.load(f)
        self.ins = Columns({k: ins[k].copy() for k in ins.dtype.names})
        self.func_of_ins = np.repeat(np.arange(len(self.funcs)), np.diff(self.first))

    def _make(self, cache):
        funcs = _functions(Exe(self.path))
        chunks = [funcs[i:i + CHUNK] for i in range(0, len(funcs), CHUNK)]
        with multiprocessing.Pool(initializer=_start, initargs=(self.path,)) as pool:
            parts = pool.map(_chunk, chunks, chunksize=1)
        ins, calls, nodes, at, nat = [], [], [], 0, 0
        for I, sizes, C, N, ncount in parts:
            I["base"][I["base"] >= 0] += nat
            C["ins"] += at
            for k in ("a0", "a1", "a2", "a3"):
                C[k] += nat
            N["parent"][N["parent"] >= 0] += nat
            ins.append(I); calls.append(C); nodes.append(N)
            at += len(I); nat += len(N)
        sizes = np.concatenate([p[1] for p in parts])
        ncount = np.concatenate([p[4] for p in parts])
        first = np.concatenate([[0], np.cumsum(sizes)]).astype(np.int64)
        table = np.array([(a, b, e) for a, b, e in funcs], dtype=[("start", "<u4"), ("end", "<u4"), ("entry", "?")])
        with open(cache, "wb") as f:
            pickle.dump((np.concatenate(ins), first, table, np.concatenate(calls), np.concatenate(nodes),
                         np.repeat(np.arange(len(funcs)), ncount).astype(np.int32)), f, protocol=4)

    def function(self, at):
        """The number of the function holding address at, or -1."""
        i = int(np.searchsorted(self.funcs["start"], at, side="right")) - 1
        return i if i >= 0 and at < self.funcs["end"][i] else -1

    def instruction(self, at):
        """The number of the instruction that starts at or holds address at, or -1."""
        i = int(np.searchsorted(self.ins["at"], at, side="right")) - 1
        return i if i >= 0 and at < int(self.ins["at"][i]) + int(self.ins["size"][i]) else -1


if __name__ == "__main__":
    import time
    for p in sys.argv[1:]:
        t = time.time()
        x = Index(p)
        print(p, len(x.funcs), "functions", len(x.ins), "instructions", len(x.nodes), "origins", f"{time.time() - t:.0f} s")
