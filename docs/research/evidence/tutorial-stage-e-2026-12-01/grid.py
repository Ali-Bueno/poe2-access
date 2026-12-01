import glob, os, heapq, math
D = r'D:\code\c#\poe 2 access mod\host\Poe2Access\bin\Release\net10.0-windows\win-x64\Plugins\Poe2Accessibility\debug'
CELL = 250 / 23.0
class Grid:
    def __init__(self, path=None):
        path = path or sorted(glob.glob(D + r'\terrain-*.walkable'), key=os.path.getmtime)[-1]
        self.raw = open(path, 'rb').read()
        self.bpr = 794 if len(self.raw) % 794 == 0 else None
        self.h = len(self.raw) // self.bpr; self.w = self.bpr * 2
    def v(self, cx, cy):
        if not (0 <= cx < self.w and 0 <= cy < self.h): return 0
        b = self.raw[cy * self.bpr + cx // 2]
        return (b & 15) if cx % 2 == 0 else (b >> 4)
    def path(self, a, b, minv=2):
        """A* over cells with clearance >= minv; a, b cells; returns list of cells."""
        best = {a: 0}; prev = {}; pq = [(0, a)]
        while pq:
            f, c = heapq.heappop(pq)
            if c == b: break
            for dx in (-1, 0, 1):
                for dy in (-1, 0, 1):
                    if not dx and not dy: continue
                    n = (c[0] + dx, c[1] + dy)
                    if self.v(*n) < minv: continue
                    g = best[c] + (1.414 if dx and dy else 1) + (4 - min(self.v(*n), 4)) * 0.3
                    if g < best.get(n, 1e18):
                        best[n] = g; prev[n] = c
                        heapq.heappush(pq, (g + math.hypot(n[0] - b[0], n[1] - b[1]), n))
        if b not in prev and a != b: return None
        out = [b]
        while out[-1] != a: out.append(prev[out[-1]])
        return out[::-1]
