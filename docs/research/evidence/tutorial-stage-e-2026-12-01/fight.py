import sys, time, math, lib
w = lib.W()
LIMIT = float(sys.argv[1]) if len(sys.argv) > 1 else 120
SHOOT_MIN = float(sys.argv[2]) if len(sys.argv) > 2 else 800
SHOOT_MAX = SHOOT_MIN + 300
t0 = time.time(); last_flask = 0; last_roll = 0; last_anim = None; drinks = 0; rolls = 0; bolts = 0; mana_drinks = 0
sched = None  # (time, kind)
WIND = {135: (0.7, 'perp'), 13: (0.9, 'away'), 71: (0.45, 'away'), 77: (0.45, 'away')}
def log(*a): print('%6.1f' % (time.time() - t0), *a, flush=True)
def vec(s, m, kind, side=1):
    dx, dy = s['x'] - m['x'], s['y'] - m['y']
    if kind == 'perp': dx, dy = -dy * side, dx * side
    return lib.screen_vec(dx, dy)
side = 1
while time.time() - t0 < LIMIT:
    s = w.snap()
    ms = [m for m in s['mons'] if 'SwollenMillerBoss' in m['name']]
    if s['life'] <= 0: log('PLAYER DEAD'); break
    if not ms: log('no miller'); break
    m = ms[0]; d = lib.dist(s, m)
    if (m['life'] or 0) <= 0: log('MILLER DEAD'); break
    now = time.time()
    if m['anim'] != last_anim:
        if m['anim'] in WIND:
            delay, kind = WIND[m['anim']]
            if d < 900: sched = (now + delay, kind, m['anim'])
            log('windup', m['anim'], 'd', round(d), 'life', s['life'], 'miller', m['life'], 'sched', bool(sched and d < 900))
        last_anim = m['anim']
    if s['life'] < 33 and now - last_flask > 1.5 and drinks < 8:
        lib.multi(names=['dpad-left'], seconds=0.12); last_flask = now; drinks += 1; log('flask life', s['life'], 'n', drinks); continue
    if sched and now >= sched[0]:
        side = -side
        lib.multi(names=['circle'], left=vec(s, m, sched[1], side), seconds=0.3); rolls += 1
        log('ROLL', sched[1], 'for anim', sched[2], 'd', round(d), 'life', s['life']); sched = None; last_roll = now; continue
    if d < 650 or m['anim'] == 4 and d < 900:
        lib.multi(left=vec(s, m, 'away'), seconds=0.25); continue
    if d > SHOOT_MAX:
        lib.multi(left=lib.screen_vec(m['x'] - s['x'], m['y'] - s['y']), seconds=0.4); continue
    if bolts and bolts % 9 == 0 and mana_drinks < 6:
        lib.multi(names=['dpad-right'], seconds=0.12); mana_drinks += 1; bolts += 1; log('mana flask'); continue
    lib.multi(names=['r1'], right=lib.screen_vec(m['x'] - s['x'], m['y'] - s['y']), seconds=0.25); bolts += 1
    if bolts % 3 == 0: log('bolt d', round(d), 'life', s['life'], 'miller', m['life'], 'anim', m['anim'])
log('end drinks', drinks, 'rolls', rolls, 'bolts', bolts)
