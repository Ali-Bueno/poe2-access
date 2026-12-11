"""Which instructions of an exe read the same kind of object, by where their base registers came from (codeindex.py)."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from codeindex import ARG, LEA, MAX_DEPTH, RET, ROOTED, RSP, UNKNOWN, np
from codepairs import mix

RET_CALLERS = 1500      # a function more places call returns anything (an allocator, a list's element), not one kind of object
UP_LEAST = 8            # instructions of a function before its callers' objects are taken for its own: shorter ones the linker folds
K = [np.uint64(0x9E3779B97F4A7C15 * (2 * i + 3) & (1 << 64) - 1) for i in range(8)]


class Objects:
    """The origins of an Index by what they are, not by where: one key for all that a given function returns, one for a
    function's argument, one for a member loaded from either."""

    def __init__(self, x, named=()):
        """named: functions whose result is one kind of object however many places call them (components' getters)."""
        self.x = x
        N = x.nodes
        val = N["val"].astype(np.uint64)
        key = mix(val ^ K[0]) ^ mix(N["kind"].astype(np.uint64) ^ K[1])
        arg = N["kind"] == ARG
        key[arg] = self.arg_key(x.node_func[arg], N["val"][arg])
        unknown = N["kind"] == UNKNOWN
        key[unknown] = mix(np.nonzero(unknown)[0].astype(np.uint64) ^ K[2])
        child = np.nonzero(N["parent"] >= 0)[0]
        own = key[child].copy()
        for _ in range(MAX_DEPTH + 1):
            key[child] = mix(own ^ mix(key[N["parent"][child]] ^ K[3]))
        self.key = key
        rooted = np.isin(N["kind"], ROOTED)
        for _ in range(MAX_DEPTH + 1):
            rooted[child] = rooted[N["parent"][child]]
        self.rooted = np.unique(key[rooted])
        frame = unknown & ((N["val"] & 31) == RSP)      # a function's own stack is no object
        for _ in range(MAX_DEPTH + 1):
            frame[child] = frame[N["parent"][child]] & (N["kind"][child] == LEA)
        starts = {int(s): i for i, s in enumerate(x.funcs["start"])}
        C = x.calls
        callee = np.array([starts.get(int(t), -1) for t in x.ins["target"][C["ins"]]], dtype=np.int64)
        real = callee >= 0
        self.callers = np.bincount(callee[real], minlength=len(x.funcs))
        size = np.diff(x.first)
        passed, received, up = [], [], []
        for k in range(4):
            a = C[f"a{k}"][real]
            passed.append(key[a])
            received.append(self.arg_key(callee[real], np.full(real.sum(), k)))
            up.append((size[callee[real]] >= UP_LEAST))
        passed, received, up = np.concatenate(passed), np.concatenate(received), np.concatenate(up)
        order = np.argsort(passed)
        self.down = passed[order], received[order]
        order = np.argsort(received[up])
        self.upward = received[up][order], passed[up][order]
        # what a function returned is one kind of object only while few places call it
        many = {int(x.funcs["start"][i]) for i in np.nonzero(self.callers > RET_CALLERS)[0]} - set(named)
        ret = np.nonzero(N["kind"] == RET)[0]
        bad = ret[[int(v) in many or int(v) not in starts for v in N["val"][ret]]]
        self.refused = set(key[bad].tolist())
        base = x.ins["base"]
        self.base = np.where((base >= 0) & ~frame[np.maximum(base, 0)], key[np.maximum(base, 0)], np.uint64(0))

    @staticmethod
    def arg_key(func, n):
        return mix(func.astype(np.uint64) * np.uint64(4) + n.astype(np.uint64) ^ K[4]) ^ K[5]

    @staticmethod
    def ret_key(function):
        """The key of what the function at that address returns."""
        return int((mix(np.array([function], np.uint64) ^ K[0]) ^ mix(np.array([RET], np.uint64) ^ K[1]))[0])

    @staticmethod
    def _follow(edges, keys):
        src, dst = edges
        lo, hi = np.searchsorted(src, keys), np.searchsorted(src, keys, side="right")
        out = [dst[a:b] for a, b in zip(lo, hi) if b > a]
        return np.unique(np.concatenate(out)) if out else np.zeros(0, np.uint64)

    def spread(self, seeds, rounds=3, most=4000):
        """The keys of the objects the seeds' ones are handed on as: to the functions called with them, and from the
        callers of the functions that read them as an argument (but not all that some function returns, because one of its
        results was handed on so). Stops growing past `most`."""
        known = set(int(k) for k in seeds if int(k) and int(k) not in self.refused)
        fresh = np.array(sorted(known), dtype=np.uint64)
        for r in range(rounds):
            if not len(fresh) or len(known) > most:
                break
            parts = [self._follow(self.down, fresh)]
            if r == 0:
                above = self._follow(self.upward, fresh)
                parts.append(above[~np.isin(above, self.rooted)])
            got = np.concatenate(parts)
            new = [int(k) for k in got.tolist() if k not in known and k not in self.refused]
            known |= set(new)
            fresh = np.array(sorted(set(new)), dtype=np.uint64)
        return np.array(sorted(known), dtype=np.uint64)
