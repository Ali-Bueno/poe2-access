import sys, math, time, json, os
sys.path.insert(0, r'D:\code\c#\poe 2 access mod\tools\computer_use')
import fight_trace as ft
import pad

fight_trace_start = time.perf_counter()
ft.START = fight_trace_start

class W:
    def __init__(self):
        self.g = ft.Game()

    def snap(self):
        m, g = self.g.memory, self.g
        area = g.area()
        player = m.q(area + ft.LOCAL_PLAYER)
        parts = g.lookup(player)
        here = m.unpack('<3f', parts['Render'] + ft.RENDER_POSITION)
        life = m.one('<i', parts['Life'] + ft.LIFE_CURRENT)
        mons = []
        for eid, e in g.awake(area):
            path = g.path(e)
            if not path.startswith('Metadata/Monsters'):
                continue
            p = g.lookup(e)
            r, a = p.get('Render'), p.get('Actor')
            if not r:
                continue
            pl = m.unpack('<3f', r + ft.RENDER_POSITION)
            lf = m.one('<i', p['Life'] + ft.LIFE_CURRENT) if 'Life' in p else None
            rar = m.one('<i', p['ObjectMagicProperties'] + ft.RARITY) if 'ObjectMagicProperties' in p else 0
            act = 0
            if a:
                ac = m.q(a + ft.ACTION)
                act = m.one('<H', ac + ft.ACTION_TYPE) if ac else 0
            mons.append(dict(id=eid, name=path.split('/')[-1], x=pl[0], y=pl[1], life=lf, rar=rar, act=act, anim=m.one('<i', a + ft.ANIMATION_ID) if a else None, path=path))
        return dict(x=here[0], y=here[1], life=life, mons=mons, area=area)

def dist(a, b):
    return math.hypot(a['x'] - b['x'], a['y'] - b['y'])

def screen_vec(dx, dy):
    """world delta -> stick vec (screen, y down). The camera is turned an eighth: stick left+up (screen -1,-1) walks +x +y."""
    # screen up (0,-1) -> world (+x,+y)/sqrt2 ... derive: world = R*screen. up->(+,+), left->(-,+) so right->(+,-), down->(-,-)
    # world x = (-sy + sx)/..: up(0,-1): x=+ ; right(1,0): x=+  => x ~ sx - sy ; y: up + ; right - => y ~ -sx - sy
    # invert: sx = (x - y)/2, sy = -(x + y)/2
    sx, sy = (dx - dy) / 2.0, -(dx + dy) / 2.0
    n = math.hypot(sx, sy) or 1
    return (sx / n, sy / n)

def multi(names=(), left=None, right=None, seconds=0.2):
    pad.send(dict(action='multi', names=list(names), left=left, right=right, seconds=seconds))
