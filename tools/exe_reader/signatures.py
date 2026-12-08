"""Makes the byte signatures of catalog/code-fields.txt from the game's exe, read as a file: nothing is run or attached.

A signature is a run of whole instructions with every displacement, immediate and branch operand wildcarded, the field's
own operand marked with ^. It is kept only when it hits once in .text and has at least 12 fixed bytes
(docs/research/exe-layouts.md, "Signatures"); two from different functions must agree for the mod to believe them.

  sites   <value> [size]     every instruction whose displacement is <value> (hex), grouped by function, to pick from
  make    <rva> [...]        a signature for the instruction at each <rva> (hex), its displacement the operand
  check   [code-fields.txt]  each catalog line read against this exe: hits per signature and the value read
  show    <rva> [before after]  the instructions around <rva>

Run: py -B -I tools/exe_reader/signatures.py <command> ...   (needs capstone and numpy)
The exe is common.EXE, or the file POE2_EXE names: run `check` on every archived build before a line is kept. A line a
patch broke is first followed by reanchor.py, which uses these rules on two exes at once (the Exe class).
"""
import os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from common import PE, EXE, np
import capstone

sys.stdout.reconfigure(encoding="utf-8", errors="replace")
MIN_FIXED = 12          # fixed bytes a signature needs: fewer are unique by accident
MAX_BYTES = 48          # a longer one crosses more code than a patch leaves alone
MAX_BEFORE = 3          # instructions before the field's own that a signature may start at
CATALOG = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Poe2Accessibility", "catalog", "code-fields.txt")

md = capstone.Cs(capstone.CS_ARCH_X86, capstone.CS_MODE_64)
md.detail = True


LEAF_REACH = 0x400      # how far a leaf (no .pdata row) is searched for its padding on either side
GRAM = 4                # bytes per key of the hit index


class Exe:
    """One exe's .text and .pdata, read as a file, with the signature rules applied to it."""

    def __init__(self, path=None):
        self.path = path or os.environ.get("POE2_EXE") or EXE
        self.pe = PE(self.path)
        self.img = self.pe.img
        text = self.pe.sec(".text")
        self.T0, self.T1 = text["va"], text["va"] + text["vsize"]
        self.text = self.img[self.T0:self.T1]
        F = self.pe.funcs()
        self.FB, self.FE = F[:, 0].astype(np.int64), F[:, 1].astype(np.int64)
        self.keys = self.offsets = None

    def func_of(self, a):
        """The .pdata function holding a; else the leaf around it: from the 16-aligned byte after int3 padding (or the
        end of the .pdata function before it) to the next such padding. Leaf getters have no .pdata row."""
        img, FB, FE, T0, T1 = self.img, self.FB, self.FE, self.T0, self.T1
        i = int(np.searchsorted(FB, a, side="right")) - 1
        if i >= 0 and FB[i] <= a < FE[i]:
            return int(FB[i]), int(FE[i])
        if not T0 <= a < T1:
            return None
        floor = max(T0, int(FE[i]) if i >= 0 else T0, a - LEAF_REACH)
        ceil = min(T1, int(FB[i + 1]) if i + 1 < len(FB) else T1, a + LEAF_REACH)
        start = next((p for p in range(a - a % 16, floor - 1, -16) if p == floor or img[p - 1] == 0xCC), None)
        end = next((p for p in range(a - a % 16 + 16, ceil, 16) if img[p - 1] == 0xCC), ceil)
        if start is None:
            return None
        while end > a and img[end - 1] == 0xCC:
            end -= 1
        return (start, end) if start <= a < end else None

    def decode(self, f):
        return list(md.disasm(self.img[f[0]:f[1]], f[0]))

    def index(self):
        """Sorts every 4-byte run of .text once, so hits() looks a signature up instead of scanning (about 10 s)."""
        if self.keys is None:
            key = np.ndarray((len(self.text) - GRAM + 1,), "<u4", buffer=self.text, strides=(1,))
            order = np.argsort((key & 0xFFFF).astype(np.uint16), kind="stable")
            order = order[np.argsort((key >> 16).astype(np.uint16)[order], kind="stable")]
            self.keys, self.offsets = key[order], order.astype(np.uint32)
        return self

    def hits(self, sig):
        """Every .text address where the signature's bytes match, wildcards and ^ aside."""
        toks = [t for t in sig if t != "^"]
        starts = self._candidates(toks)
        if starts is None:
            body = b"".join(b"." if t == "??" else re.escape(bytes([int(t, 16)])) for t in toks)
            return [m.start() + self.T0 for m in re.finditer(b"(?s)(?=" + body + b")", self.text)]
        code = self.pe.np[self.T0:self.T1]
        starts = starts[(starts >= 0) & (starts <= len(code) - len(toks))]
        for i, t in enumerate(toks):
            if t != "??" and len(starts):
                starts = starts[code[starts + i] == int(t, 16)]
        return sorted((starts + self.T0).tolist())

    def _candidates(self, toks):
        """Offsets where the signature may start: the index's keys whose top two to four bytes are its rarest fixed run,
        else a scan for its longest run; None when no run narrows the search."""
        if self.keys is not None:
            best = None
            for g in range(2 - GRAM, len(toks) - GRAM + 1):     # the key covering toks[g:g + 4]
                top = 0
                while top < GRAM and 0 <= g + GRAM - 1 - top and toks[g + GRAM - 1 - top] != "??":
                    top += 1
                if top < 2:
                    continue
                run = bytes(int(t, 16) for t in toks[g + GRAM - top:g + GRAM])
                low = 8 * (GRAM - top)
                v = int.from_bytes(run, "little") << low
                lo = int(np.searchsorted(self.keys, np.uint32(v)))
                hi = int(np.searchsorted(self.keys, np.uint32(v + (1 << low) - 1), side="right"))
                if best is None or hi - lo < best[0]:
                    best = (hi - lo, lo, hi, g)
            if best:
                n, lo, hi, g = best
                return self.offsets[lo:hi].astype(np.int64) - g
        runs, at = [], 0
        for i, t in enumerate(toks + ["??"]):
            if t == "??":
                runs.append((i - at, at))
                at = i + 1
        n, at = max(runs)
        if n < GRAM:
            return None
        run = bytes(int(t, 16) for t in toks[at:at + n])
        out, p = [], self.text.find(run)
        while p != -1:
            out.append(p - at)
            p = self.text.find(run, p + 1)
        return np.array(out, dtype=np.int64)

    def read(self, sig, size):
        """(value, hit) where the signature hits once, else (None, number of hits)."""
        toks = sig.split() if isinstance(sig, str) else sig
        found = self.hits(toks)
        if len(found) != 1:
            return None, len(found)
        at = found[0] + toks.index("^")
        return int.from_bytes(self.img[at:at + size], "little", signed=size > 1), found[0]

    def make(self, rva, operand=None):
        """Signatures for the instruction at rva: one starting at it, and one starting a few instructions before. The
        operand marked is its displacement, or the displacement or immediate starting at byte <operand> of it."""
        f = self.func_of(rva)
        if not f:
            return [], "no .pdata function"
        ins = self.decode(f)
        at = next((i for i, x in enumerate(ins) if x.address == rva), None)
        if at is None:
            return [], "not an instruction's start (decoded from the function's)"
        places = operands(ins[at])
        disp = places[0] if operand is None else next((p for p in places if p and p[0] == operand), None)
        if not disp:
            return [], "the instruction has no such operand capstone and its bytes agree on"
        found = []
        for back in range(0, MAX_BEFORE + 1):
            if at - back < 0:
                break
            sig = []
            for i in range(at - back, len(ins)):
                sig += tokens(ins[i], disp[0] if i == at else None)
                size = sum(1 for t in sig if t != "^")
                fixed = sum(1 for t in sig if t not in ("^", "??"))
                if size > MAX_BYTES:
                    break
                if i >= at and fixed >= MIN_FIXED and len(self.hits(sig)) == 1:
                    while sig[-1] == "??" and i > at:   # a trailing operand adds nothing
                        sig.pop()
                    if len(self.hits(sig)) == 1:
                        found.append((back, disp[1], " ".join(sig)))
                    break
        return found, None


def line(x, mark="  "):
    return f"   {mark} {x.address:#9x}  {x.bytes.hex(' '):<32} {x.mnemonic} {x.op_str}"


def operands(x):
    """(offset, size) of the displacement and of the immediate or branch operand in the instruction; None for each it lacks.

    Capstone's encoding is checked against the bytes: after some prefixes it points at the wrong place.
    """
    disp = imm = None
    if x.disp_size and x.disp_offset:
        raw = int.from_bytes(x.bytes[x.disp_offset:x.disp_offset + x.disp_size], "little", signed=True)
        if raw == x.disp or (x.disp_size == 4 and "rip" in x.op_str):
            disp = (x.disp_offset, x.disp_size)
    if x.imm_size and x.imm_offset:
        imm = (x.imm_offset, x.imm_size)
    return disp, imm


def tokens(x, operand_at=None):
    out = [f"{b:02X}" for b in x.bytes]
    disp, imm = operands(x)
    for place in (disp, imm):
        if place:
            for i in range(place[0], place[0] + place[1]):
                out[i] = "??"
    if operand_at is not None:
        out.insert(operand_at, "^")
    return out


def cmd_sites(X, value, size=None):
    value = int(value, 16)
    by_func = {}
    for width in ((1, 4) if size is None else (int(size),)):
        if width == 1 and not 0 <= value < 0x80:
            continue
        needle = value.to_bytes(width, "little")
        for m in re.finditer(re.escape(needle), X.text):
            f = X.func_of(m.start() + X.T0)
            if f:
                by_func.setdefault(f, set()).add(m.start() + X.T0)
    shown = 0
    for f, places in sorted(by_func.items()):
        ins = X.decode(f)
        mine = [x for x in ins if any(x.address <= p < x.address + x.size for p in places) and operands(x)[0]
                and x.disp == value and "rsp" not in x.op_str and "rip" not in x.op_str]
        if mine:
            shown += 1
            print(f"function {f[0]:#x}..{f[1]:#x}")
            for x in mine:
                print(line(x))
    print(f"{shown} functions")


def cmd_make(X, rvas):
    for arg in rvas:
        rva = int(arg, 16)
        found, why = X.make(rva)
        f = X.func_of(rva)
        print(f"== {rva:#x}" + (f" in function {f[0]:#x}" if f else "") + (f": {why}" if why else ""))
        for back, size, sig in found:
            print(f"   size {size}, from {back} before: {sig}")
        if not found and not why:
            print("   none unique within the limits")


def cmd_check(X, path=CATALOG):
    bad = 0
    for row in open(path, encoding="utf-8"):
        cols = row.rstrip("\n").split("\t")
        if not row.strip() or row.startswith("#") or len(cols) < 5:
            continue
        name, target, want, size = cols[0], cols[1], int(cols[2], 16), int(cols[3])
        reads = []
        for sig in cols[4:]:
            value, hit = X.read(sig, size)
            reads.append((value, X.func_of(hit) if value is not None else hit))
        values = {v for v, _ in reads if v is not None}
        funcs = {f for v, f in reads if v is not None}
        ok = len(values) == 1 and len([v for v, _ in reads if v is not None]) >= 2 and values == {want}
        bad += not ok
        note = "" if len(funcs) != 1 or len(reads) < 2 else " (one function)"
        print(f"{'ok ' if ok else 'BAD'} {name} -> {target} want {want:#x}: " +
              ", ".join(f"{v:#x}" if v is not None else f"{n} hits" for v, n in reads) + note)
    print(f"{bad} lines the mod would not believe")


def cmd_show(X, rva, before="6", after="8"):
    rva = int(rva, 16)
    f = X.func_of(rva)
    if not f:
        print("no .pdata function; bytes", X.img[rva:rva + 16].hex(" "))
        return
    ins = X.decode(f)
    at = next((i for i, x in enumerate(ins) if x.address <= rva < x.address + x.size), 0)
    print(f"function {f[0]:#x}..{f[1]:#x}")
    for x in ins[max(0, at - int(before)):at + int(after) + 1]:
        print(line(x, ">>" if x.address <= rva < x.address + x.size else "  "))


if __name__ == "__main__":
    command, args = (sys.argv[1] if len(sys.argv) > 1 else ""), sys.argv[2:]
    if command == "sites" and args:
        cmd_sites(Exe(), *args[:2])
    elif command == "make" and args:
        cmd_make(Exe().index(), args)
    elif command == "check":
        cmd_check(Exe().index(), *args[:1])
    elif command == "show" and args:
        cmd_show(Exe(), *args[:3])
    else:
        print(__doc__)
