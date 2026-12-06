"""Checks web layout tips against the level graphs and room files (docs/research/map-hints.md, 2026-12-06).

    py -I webtips.py <dump> nodes <area file prefix, e.g. act1_1_13_1> [node regex]
        per graph: the named nodes (x, y), the graph's size, and the bearing/distance of each from the entrance node;
        the shortest node path from the entrance to every named node (names only).
    py -I webtips.py <dump> rooms <area file prefix> <model regex>
        rooms (.arm) and tiles (.tst -> .tdt -> .tmd) of the area that place a model or object matching the regex,
        with the room's tag (the graph node tag that asks for it) and count.
    py -I webtips.py <dump> tiles <area file prefix> <regex>
        the area's tile-set .tdt keys, the .tgt art they point to and their edges/tags, for keys/art matching the regex.
    py -I webtips.py <dump> unique <area file prefix> <room-name regex>
        models placed only in the matching rooms (no other room or tile of the area), the tile tags only they ask for and
        the .tgt art of those tiles with how many .tdt keys share it: the distinctive detectors of a place.

<dump> is the flat dump of tools/research/topology/cues.py (t/, tmd/, b/). Bearings: degrees CCW from graph +x with
graph +y as 90 (the graph's own frame; how it maps to the screen is not settled here).
"""
import collections, glob, math, os, re, sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'topology'))
from graphs import parse  # noqa: E402
from cues import placements, strs  # noqa: E402

ENTRY = re.compile(r'^entrance|^entry|hunting_grounds|stairsintro|^start', re.I)


def graphs(dump, area):
    out = []
    for f in sorted(glob.glob(f'{dump}/t/metadata_terrain_gallows_{area}_graphs_*.?gr')):
        try:
            p = parse(f)
        except Exception:
            p = None
        if p:
            out.append((os.path.basename(f).split('_graphs_')[1], p))
    return out


def bfs(adj, s):
    prev, q = {s: None}, [s]
    for x in q:
        for y in adj[x]:
            if y not in prev:
                prev[y] = x; q.append(y)
    return prev


def nodes_cmd(dump, area, pat):
    for g, (size, nodes, edges) in graphs(dump, area):
        adj = collections.defaultdict(set)
        for u, v, et, _ in edges:
            if u < len(nodes) and v < len(nodes):
                adj[u].add(v); adj[v].add(u)
        ent = next((i for i, n in enumerate(nodes) if ENTRY.search(n[2])), None)
        print(f'{g} size {size}')
        if ent is None:
            print('   no entrance node:', sorted({n[2] for n in nodes if n[2]}))
            continue
        ex, ey = nodes[ent][0], nodes[ent][1]
        prev = bfs(adj, ent)
        for i, (x, y, name, tags) in enumerate(nodes):
            if not name or (pat and not re.search(pat, name)):
                continue
            b = math.degrees(math.atan2(y - ey, x - ex)) if (x, y) != (ex, ey) else 0
            path, k = [], i
            while k is not None and k in prev:
                if nodes[k][2]:
                    path.append(nodes[k][2])
                k = prev[k]
            print(f'   {name:28s} ({x:4d},{y:4d}) tags {tags} from entrance {b:6.0f} deg {math.hypot(x - ex, y - ey):6.0f}'
                  f' | path {" < ".join(path)}')


def rooms_cmd(dump, area, pat):
    rx = re.compile(pat, re.I)
    for f in sorted(glob.glob(f'{dump}/t/metadata_terrain_gallows_{area}_rooms_*.arm')):
        L = open(f, encoding='utf-8-sig', errors='replace').read().split('\n')
        try:
            n = int(L[1]); tag = L[2 + n + 2].strip()
        except (ValueError, IndexError):
            tag = '?'
        c = collections.Counter(ao or ot for x, y, yaw, ao, ot in placements(f) if rx.search(ao or ot or ''))
        if c:
            print(f'room {f.split("_rooms_")[1]:40s} tag {tag:20s} {dict(c.most_common(5))}')
    tdt = tdt_index(dump)
    for t in tileset(dump, area):
        tmd = tdt.get(t.lower().replace('/', '_'), {}).get('tmd')
        if not tmd:
            continue
        p = os.path.join(dump, 'tmd', tmd.lower().replace('/', '_'))
        if os.path.exists(p):
            c = collections.Counter(ao or ot for x, y, yaw, ao, ot in placements(p) if rx.search(ao or ot or ''))
            if c:
                print(f'tile {t:60s} {dict(c.most_common(3))}')


def tileset(dump, area):
    out = []
    for f in glob.glob(f'{dump}/t/metadata_terrain_gallows_{area}_*.tst'):
        out += re.findall(r'"([^"]+\.tdt)"', open(f, encoding='utf-8-sig', errors='replace').read())
    return out


def tdt_index(dump):
    out = {}
    for f in glob.glob(os.path.join(dump, 'b', '*.tdt')):
        ss = strs(f)
        out[os.path.basename(f)] = {'tmd': next((s for s in ss if s.lower().endswith('.tmd')), None),
                                    'tgt': [s for s in ss if s.lower().endswith('.tgt')],
                                    'et': [s for s in ss if s.lower().endswith('.et')],
                                    'tags': [s for s in ss if '/' not in s and '.' not in s]}
    return out


def tiles_cmd(dump, area, pat):
    rx = re.compile(pat, re.I)
    tdt = tdt_index(dump)
    for t in tileset(dump, area):
        d = tdt.get(t.lower().replace('/', '_'), {})
        if rx.search(t) or any(rx.search(s) for s in d.get('tgt', []) + d.get('tags', [])):
            print(f'{t}\n    tgt {d.get("tgt")} tags {d.get("tags")} et {[e.split("/")[-1] for e in d.get("et", [])]}')


def room_strings(f):
    """The header strings of a room (.arm): grounds, edges and the tile tags it asks for."""
    L = open(f, encoding='utf-8-sig', errors='replace').read().split('\n')
    try:
        n = int(L[1])
    except ValueError:
        return set()
    return {s.strip().strip('"') for s in L[2:2 + n]}


def unique_cmd(dump, area, pat):
    """Models and tile art that only the rooms matching <pat> carry in the area: the distinctive detectors.

    Models: placed in a matching room (or a composite part of one) and in no other room or tile of the area.
    Tile art: .tgt of a tile whose tags only matching rooms ask for, and which no other .tdt of the tile set points to.
    """
    rx = re.compile(pat, re.I)
    rooms = sorted(glob.glob(f'{dump}/t/metadata_terrain_gallows_{area}_rooms_*.arm'))
    mine, other = collections.Counter(), collections.Counter()
    tags_mine, tags_other = set(), set()
    for f in rooms:
        hit = bool(rx.search(f.split('_rooms_')[1]))
        c = collections.Counter(base(ao or ot) for x, y, yaw, ao, ot in placements(f) if ao or ot)
        (mine if hit else other).update(c)
        s = {x for x in room_strings(f) if '/' not in x and '.' not in x}
        (tags_mine if hit else tags_other).update(s)
    tdt = tdt_index(dump)
    ts = tileset(dump, area)
    for t in ts:
        tmd = tdt.get(t.lower().replace('/', '_'), {}).get('tmd')
        p = os.path.join(dump, 'tmd', (tmd or '').lower().replace('/', '_'))
        if tmd and os.path.exists(p):
            other.update(base(ao or ot) for x, y, yaw, ao, ot in placements(p) if ao or ot)
    for f in glob.glob(f'{dump}/t/metadata_terrain_gallows_{area}_*.ddt'):   # random scatter over the whole area
        other.update(base(m) for m in re.findall(r'"([^"]+\.ao)"', open(f, encoding='utf-8-sig', errors='replace').read()))
    print('models only in', pat + ':')
    for m, k in mine.most_common():
        if m not in other and not re.search(r'Doodad$|marker|Blocker|invisible|Audio|/Tools/', m, re.I):
            print(f'   {k:3d} {m}')
    only = tags_mine - tags_other
    print('tags only these rooms ask for:', sorted(only))
    art = collections.defaultdict(set)
    for t in ts:
        for g in tdt.get(t.lower().replace('/', '_'), {}).get('tgt', []):
            art[g].add(t)
    for t in ts:
        d = tdt.get(t.lower().replace('/', '_'), {})
        if set(d.get('tags', [])) & only:
            for g in d.get('tgt', []):
                print(f'   tile {t} tags {d["tags"]} -> {g} (tdts using this art: {len(art[g])})')


def base(model):
    return model.replace('\\', '/').split('/')[-1] if '/' in model else model


if __name__ == '__main__':
    dump, cmd, area = sys.argv[1:4]
    arg = sys.argv[4] if len(sys.argv) > 4 else ''
    {'nodes': nodes_cmd, 'rooms': rooms_cmd, 'tiles': tiles_cmd, 'unique': unique_cmd}[cmd](dump, area, arg)
