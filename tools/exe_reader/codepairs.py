"""The instructions two builds of the exe share: their functions matched by their own code, then aligned one by one.

A pair of functions is taken when their whole code is alike and nothing else is, when they share code found once in each
exe, or when functions already matched call them at the same place. Cached as codeindex.py's arrays are.
"""
import bisect, difflib, multiprocessing, os, pickle, sys, tempfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from codeindex import Index, np

GRAMS = ((6, "exact"), (10, "shape"))   # runs of instructions that, found once in each exe, vote for a pair of functions
MIN_VOTES = 2
ALIKE = 0.5             # share of instructions (as a bag) two functions called at the same place must have in common
WHOLE_MIN = 5           # instructions a function needs to be matched by its whole code
ROUNDS = 5
SEGMENT = 4_000_000     # instruction pairs compared between two anchors, at most
P = np.uint64(0x9E3779B97F4A7C15)


def mix(a):
    a = a.astype(np.uint64) * P
    return a ^ (a >> np.uint64(29))


def powers(n):
    out = np.empty(n, dtype=np.uint64)
    v = 1
    for i in range(n):
        out[i] = v
        v = v * 0x100000001B3 & (1 << 64) - 1
    return out


def whole_hashes(x, key):
    size = np.diff(x.first)
    at = np.arange(len(x.ins)) - np.repeat(x.first[:-1], size)
    w = powers(int(size.max()))
    h = mix(x.ins[key]) * w[at]
    out = np.zeros(len(size), dtype=np.uint64)
    some = size > 0
    out[some] = np.add.reduceat(h, x.first[:-1][some])
    return out ^ mix(size)


def once(values, valid):
    """(values found exactly once among the valid ones, where)."""
    where = np.nonzero(valid)[0]
    v = values[where]
    order = np.argsort(v, kind="stable")
    v, where = v[order], where[order]
    alone = np.ones(len(v), dtype=bool)
    same = v[1:] == v[:-1]
    alone[1:] &= ~same
    alone[:-1] &= ~same
    return v[alone], where[alone]


def shared(a, b):
    va, wa = a
    vb, wb = b
    v, i, j = np.intersect1d(va, vb, assume_unique=True, return_indices=True)
    return wa[i], wb[j]


def gram_hashes(x, k, key):
    m = mix(x.ins[key])
    w = powers(k)
    out = np.zeros(len(m), dtype=np.uint64)
    for j in range(k):
        out[:len(m) - j] += m[j:] * w[j]
    size = np.diff(x.first)
    left = np.repeat(x.first[1:], size) - np.arange(len(m))
    return out, left >= k


def best(pairs_o, pairs_n, taken_o, taken_n, least):
    """Function pairs most of whose votes are for each other."""
    code = pairs_o.astype(np.int64) << 32 | pairs_n.astype(np.int64)
    code, votes = np.unique(code, return_counts=True)
    o, n = code >> 32, code & 0xFFFFFFFF
    total_o = np.bincount(o, votes, minlength=int(o.max()) + 1 if len(o) else 1)
    total_n = np.bincount(n, votes, minlength=int(n.max()) + 1 if len(n) else 1)
    good = (votes >= least) & (votes > 0.6 * total_o[o]) & (votes > 0.6 * total_n[n]) & ~taken_o[o] & ~taken_n[n]
    return o[good], n[good]


def lis(points):
    """The longest run of (o, n) points rising in both, from points sorted by o."""
    tails, links, back = [], [], []
    for k, (_, n) in enumerate(points):
        i = bisect.bisect_left(tails, n)
        if i == len(tails):
            tails.append(n); links.append(k)
        else:
            tails[i] = n; links[i] = k
        back.append(links[i - 1] if i else -1)
    out, k = [], links[-1] if links else -1
    while k >= 0:
        out.append(points[k])
        k = back[k]
    return out[::-1]


def unique_places(a, k):
    seen = {}
    for i in range(len(a) - k + 1):
        g = tuple(a[i:i + k])
        seen[g] = -1 if g in seen else i
    return {g: i for g, i in seen.items() if i >= 0}


def align(task):
    """[(index in a, index in b, the run's length)] of two functions' instructions; arguments: exact and shape of each."""
    ea, sa, eb, sb = (t.tolist() for t in task)
    ga, gb = unique_places(sa, 4), unique_places(sb, 4)
    anchors = lis(sorted((i, gb[g]) for g, i in ga.items() if g in gb))
    out = []
    edges = [(-1, -1)] + anchors + [(len(sa), len(sb))]
    for (i0, j0), (i1, j1) in zip(edges, edges[1:]):
        if i0 >= 0:
            out.append((i0, j0))
        i0, j0 = i0 + 1, j0 + 1
        if i1 <= i0 or j1 <= j0 or (i1 - i0) * (j1 - j0) > SEGMENT:
            continue
        for i, j, n in difflib.SequenceMatcher(None, sa[i0:i1], sb[j0:j1], autojunk=False).get_matching_blocks():
            out += [(i0 + i + k, j0 + j + k) for k in range(n)]
    runs, at = [], 0
    while at < len(out):
        end = at + 1
        while end < len(out) and out[end][0] == out[end - 1][0] + 1 and out[end][1] == out[end - 1][1] + 1:
            end += 1
        runs += [(i, j, end - at) for i, j in out[at:end]]
        at = end
    return np.array(runs, dtype=np.int32).reshape(-1, 3)


class Pairs:
    """old, new: the two Index; o, n: aligned instructions; run: how many aligned in a row; func: old function -> new."""

    def __init__(self, old_path, new_path):
        self.old, self.new = Index(old_path), Index(new_path)
        cache = os.path.join(os.environ.get("POE2_INDEX") or tempfile.gettempdir(), "codepairs-{}-{}.pickle".format(
            *(os.path.basename(os.path.dirname(p)) for p in (old_path, new_path))))
        if not os.path.exists(cache):
            made = self._make()
            with open(cache, "wb") as f:
                pickle.dump(made, f, protocol=4)
        with open(cache, "rb") as f:
            self.fo, self.fn, self.o, self.n, self.run = pickle.load(f)

    def _make(self):
        a, b = self.old, self.new
        to, tn = np.zeros(len(a.funcs), bool), np.zeros(len(b.funcs), bool)
        pairs, done = {}, {}

        def take(o, n, why):
            count = 0
            for i, j in zip(o.tolist(), n.tolist()):
                if not to[i] and not tn[j]:
                    pairs[i] = j
                    to[i] = tn[j] = True
                    count += 1
            print(f"  {count} functions by {why}", flush=True)

        sa, sb = np.diff(a.first), np.diff(b.first)
        ha, hb = whole_hashes(a, "exact"), whole_hashes(b, "exact")
        take(*shared(once(ha, sa >= WHOLE_MIN), once(hb, sb >= WHOLE_MIN)), "their whole code")
        for k, key in GRAMS:
            (va, la), (vb, lb) = gram_hashes(a, k, key), gram_hashes(b, k, key)
            io, jn = shared(once(va, la), once(vb, lb))
            take(*best(a.func_of_ins[io], b.func_of_ins[jn], to, tn, MIN_VOTES), f"runs of {k} ({key})")
        start_a = {int(s): i for i, s in enumerate(a.funcs["start"])}
        start_b = {int(s): i for i, s in enumerate(b.funcs["start"])}
        with multiprocessing.Pool() as pool:
            for r in range(ROUNDS):
                todo = [i for i in pairs if i not in done]
                self._align_all(pool, todo, pairs, ha, hb, done)
                o = np.concatenate([done[i][:, 0] for i in done])
                n = np.concatenate([done[i][:, 1] for i in done])
                tao, tbn = a.ins["target"][o], b.ins["target"][n]
                some = (tao > 0) & (tbn > 0)
                cand = [(start_a[x], start_b[y]) for x, y in zip(tao[some].tolist(), tbn[some].tolist()) if x in start_a and y in start_b]
                cand += self._slots(zip(tao[some].tolist(), tbn[some].tolist()), start_a, start_b)
                cand = [(x, y) for x, y in cand if not to[x] and not tn[y]]
                if not cand:
                    break
                ca = np.array(cand)
                fo, fn = best(ca[:, 0], ca[:, 1], to, tn, 1)
                keep = [k for k in range(len(fo)) if self._alike(int(fo[k]), int(fn[k]))]
                before = len(pairs)
                take(fo[keep], fn[keep], f"what calls or holds them, round {r + 1}")
                if len(pairs) - before < 20:
                    break
            self._align_all(pool, [i for i in pairs if i not in done], pairs, ha, hb, done)
        keys = sorted(done)
        rows = np.concatenate([done[i] for i in keys])
        return (np.array(keys), np.array([pairs[i] for i in keys]), rows[:, 0], rows[:, 1], rows[:, 2])

    def _align_all(self, pool, todo, pairs, ha, hb, done):
        a, b = self.old, self.new
        tasks, ids = [], []
        for i in todo:
            j = pairs[i]
            i0, i1, j0, j1 = int(a.first[i]), int(a.first[i + 1]), int(b.first[j]), int(b.first[j + 1])
            if ha[i] == hb[j]:
                n = i1 - i0
                done[i] = np.stack([np.arange(i0, i1), np.arange(j0, j1), np.full(n, n)], axis=1).astype(np.int32)
            else:
                ids.append((i, i0, j0))
                tasks.append((a.ins["exact"][i0:i1], a.ins["shape"][i0:i1], b.ins["exact"][j0:j1], b.ins["shape"][j0:j1]))
        for (i, i0, j0), runs in zip(ids, pool.imap(align, tasks, chunksize=64)):
            runs[:, 0] += i0
            runs[:, 1] += j0
            done[i] = runs

    def _alike(self, i, j):
        a, b = self.old, self.new
        x = a.ins["shape"][a.first[i]:a.first[i + 1]]
        y = b.ins["shape"][b.first[j]:b.first[j + 1]]
        if not len(x) or not len(y) or not 0.5 <= len(x) / len(y) <= 2:
            return False
        vx, cx = np.unique(x, return_counts=True)
        vy, cy = np.unique(y, return_counts=True)
        _, p, q = np.intersect1d(vx, vy, assume_unique=True, return_indices=True)
        return np.minimum(cx[p], cy[q]).sum() >= ALIKE * max(len(x), len(y))

    def _slots(self, targets, start_a, start_b):
        """Functions at the same slot of two vtables aligned instructions point at."""
        if not hasattr(self, "_img"):
            from signatures import Exe
            self._img = [Exe(x.path) for x in (self.old, self.new)]
            self._tables = set()
        out = []

        def slots(x, starts, at):
            base, found = x.pe.imagebase, []
            while len(found) < 400:
                p = int.from_bytes(x.img[at + 8 * len(found):at + 8 * len(found) + 8], "little") - base
                if p not in starts:
                    break
                found.append(starts[p])
            return found

        for t, u in set(targets):
            if (t, u) in self._tables or t < self._img[0].T1 or u < self._img[1].T1 or t % 8 or u % 8:
                continue
            self._tables.add((t, u))
            p, q = slots(self._img[0], start_a, t), slots(self._img[1], start_b, u)
            if len(p) == len(q):
                out += list(zip(p, q))
        return out


if __name__ == "__main__":
    import time
    t = time.time()
    p = Pairs(*sys.argv[1:3])
    print(len(p.fo), "functions of", len(p.old.funcs), "matched;", len(p.o), "instructions of", len(p.old.ins), f"{time.time() - t:.0f} s")
