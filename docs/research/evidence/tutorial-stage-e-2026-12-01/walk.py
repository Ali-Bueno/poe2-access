import sys, time, math, lib, grid
w = lib.W(); g = grid.Grid()
tgt = (int(sys.argv[1]), int(sys.argv[2])); stop_at = float(sys.argv[3]) if len(sys.argv) > 3 else 99999
maxsec = float(sys.argv[4]) if len(sys.argv) > 4 else 150
t0 = time.time(); last = None; stuck = 0
while time.time() - t0 < maxsec:
    s = w.snap()
    c = (round(s['x'] / grid.CELL), round(s['y'] / grid.CELL))
    mil = [m for m in s['mons'] if 'Boss' in m['name'] and 'Miller' in m['name'] and (m['life'] or 0) > 0]
    hostile = sorted(((lib.dist(s, m), m['name'][:18], m['life']) for m in s['mons'] if (m['life'] or 0) > 0 and 'Skeleton' not in m['name']))[:3]
    if mil: print('MILLER', round(lib.dist(s, mil[0])), mil[0]['life'], 'at', round(mil[0]['x']), round(mil[0]['y']), flush=True)
    print(c, s['life'], [(round(d), n, l) for d, n, l in hostile], flush=True)
    if s['life'] < 28: print('LOW'); break
    if mil and lib.dist(s, mil[0]) < stop_at: print('STOP seen'); break
    if math.hypot(c[0] - tgt[0], c[1] - tgt[1]) < 6: print('ARRIVED'); break
    p = g.path(c, tgt, 2) or g.path(c, tgt, 1)
    if not p: print('nopath'); break
    wp = p[min(len(p) - 1, 10)]
    v = lib.screen_vec((wp[0] - c[0]), (wp[1] - c[1]))
    lib.multi(left=v, seconds=0.5)
    time.sleep(0.05)
