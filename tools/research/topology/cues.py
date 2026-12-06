"""Navigation-cue sweep of every campaign area from the dumped bundles (docs/research/map-hints.md).

    py cues.py <dump> [area regex] [--all]

<dump> holds the flat dumps of tools/research/gamedata/dumper (file names are the bundle paths with '/' -> '_'):
    t/    EXTS=.arm,.ot,.dgr,.tgr,.tmd,.tsi,.rs,.tst,.gft,.et,.ddt,.gt,.ao  dumper <game> t metadata/terrain/gallows/act
    tmd/  EXTS=.tmd                    dumper <game> tmd metadata/terrain/
    ao/   EXTS=.ao                     dumper <game> ao metadata/terrain/doodads/ metadata/terrain/gallows/
    b/    BIN=1 EXTS=.tdt              dumper <game> b metadata/terrain/
(the prefix 'metadata/terrain/gallows/act' takes every act folder, so a new act's areas are swept with no change).

For each area (a folder with a master.tsi or graphs) it reads every placement in its rooms (.arm) and in the tiles of its
tile set (.tst -> .tdt -> .tmd), opens composite doodads (AOSet fixed_ao, AttachedAnimatedObject) one level down, and prints:
  1. graph rules: a ground (edge type) joining the entrance and a goal in every graph (as sweep.py);
  2. candidate cues: models/objects with a guide-like name, or a set of 3+ copies of one model turned the same way
     (an orientation pointer, like the Vastiri spears), held by few of the area's rooms; with the named graph nodes whose
     rooms hold them and whether those nodes lie on the entrance-to-goal path in every graph;
  3. a draft catalog/map-hints.json row for each, to be checked by hand (the goal is the node it is tied to, if any).
Rows already in catalog/map-hints.json are skipped unless --all.
"""
import glob, json, math, os, re, struct, sys, collections

STRONG = re.compile(r'spear|arrow|javelin|stuck|footstep|footprint|pawprint|trail|track|drag|blood_?line|bloodtrail|'
                    r'sign(?!al)|pointer|wayfind|breadcrumb|direction|guide|scroll|parchment|seal|path(?!finding)|rail', re.I)
WEAK = re.compile(r'banner|flag|lantern|cairn|letter|corpse|bodies|bodypile|carcass|dead|cart|line|crack|scatter|statue', re.I)
SKIP = re.compile(r'/tools/|invisible_blocker|marker\d|light|_lod|fog|blocker|sound|ambient|\.env$|/critters/|'
                  r'decal_?random|grass|foliage|rock|stone(?!glyph)|tree|bush|cliff|wall', re.I)
GOAL = re.compile(r'boss|exit|transition|arena|landmark|quest|village|blacksmith|generator|shrine|camp', re.I)
ENTRY = re.compile(r'^entrance|^entry|hunting_grounds|stairsintro', re.I)
NUM = re.compile(r'^-?[0-9.]+(?:e-?\d+)?$')


def area_of(name, prefixes):
    best = ''
    for p in prefixes:
        if name.startswith(p + '_') and len(p) > len(best):
            best = p
    return best


def lines(path):
    return open(path, encoding='utf-8-sig', errors='replace').read().replace('﻿', '').split('\n')


def yaw_of(nums):
    """The yaw of an .arm/.tmd placement: the angle followed by its quaternion (a, 0, 0, sin a/2, cos a/2)."""
    for i in range(len(nums) - 4):
        a, z1, z2, qz, qw = nums[i:i + 5]
        if abs(z1) < 1e-6 and abs(z2) < 1e-6 and abs(qz * qz + qw * qw - 1) < 2e-3 and abs(a) <= 6.3:
            d = (2 * math.atan2(qz, qw) - a + math.pi) % (2 * math.pi) - math.pi
            if abs(d) < 2e-3:
                return a
    return None


def placements(path):
    """(x, y, yaw, model .ao or '', object .ot path or monster) of every placement line of an .arm or .tmd."""
    out = []
    for l in lines(path):
        l = l.strip()
        if not l or l[0] not in '-0123456789' or '"' not in l:
            continue
        q = re.findall(r'"([^"]*)"', l)
        head = l.split('"')[0].split()
        try:
            nums = [float(v) for v in head if NUM.match(v)]
        except ValueError:
            continue
        if len(nums) < 2:
            continue
        ao = next((s.split(';')[-1] for s in q if s.lower().endswith('.ao')), '')
        ot = next((s for s in q if s.startswith('Metadata/') and not s.lower().endswith(('.ao', '.et', '.gt', '.tdt'))), '')
        if not ao and not ot:
            continue
        yaw = yaw_of(nums)
        if yaw is None and len(nums) == 3:   # monsters and packs: x y yaw "path"
            yaw = nums[2]
        out.append((nums[0], nums[1], yaw, ao, ot))
    return out


AO = {}


def children(dump, ao):
    """(model, yaw) of the parts of a composite doodad, one level down; [] for a plain one."""
    if ao in AO:
        return AO[ao]
    f = os.path.join(dump, 'ao', ao.lower().replace('/', '_'))
    out = []
    if os.path.exists(f):
        L = lines(f)
        for i, l in enumerate(L):
            m = re.search(r'fixed_ao = "([^"]+)"', l)
            if m:
                p = m.group(1).split()
                try:
                    out.append((p[-1], float(p[5])))
                except (ValueError, IndexError):
                    pass
            m = re.search(r'attached_object = "<root> ([^"]+\.ao)"', l)
            if m:
                yaw = None
                for k in L[i + 1:i + 4]:
                    r = re.search(r'attached_object_rotation = "([^"]+)"', k)
                    if r:
                        yaw = float(r.group(1).split()[2])
                out.append((m.group(1), yaw))
    AO[ao] = out
    return out


def base(model):
    s = model.replace('\\', '/').split('/')[-1]
    s = re.sub(r'\.(ao|ot)$', '', s, flags=re.I)
    return re.sub(r'[_]?\d+[a-z]?$', '', s, flags=re.I) or s


def folder(model):
    p = model.replace('Metadata/Terrain/Doodads/', '').replace('Metadata/Terrain/', '')
    return '/'.join(p.split('/')[:-1]) + '/' + base(model)


def aligned(yaws):
    """Circular mean (deg) and resultant length of a set of yaws; a pointer set has R near 1 (heading or its reverse)."""
    if len(yaws) < 3:
        return None
    c = sum(math.cos(2 * y) for y in yaws) / len(yaws)   # axial: a spear turned 180 degrees lies on the same line
    s = sum(math.sin(2 * y) for y in yaws) / len(yaws)
    return round(math.degrees(math.atan2(s, c) / 2)), round(math.hypot(c, s), 2)


def strs(path):
    d = open(path, 'rb').read()
    try:
        v, n = struct.unpack_from('<II', d, 0)
        return [x for x in d[8:8 + 2 * n].decode('utf-16le', 'replace').split('\0') if x]
    except Exception:
        return []


def object_kind(dump, ot):
    """How the client gets an object: D doodad listed at arrival, O networked entity, S never (server only, not sent)."""
    if not ot:
        return 'D'
    if ot.startswith('Metadata/MiscellaneousObjects/Doodad') or 'TileUpperDoodad' in ot:
        return 'D'
    f = os.path.join(dump, 't', ot.lower().replace('/', '_') + '.ot')
    if not os.path.exists(f):
        return 'O'
    t = open(f, encoding='utf-8-sig', errors='replace').read()
    if 'server_only = true' in t and 'no_serialise = true' in t:
        return 'S'
    if 'client_only = true' in t or 'no_serialise = true' in t:
        return 'D'
    return 'O'


def main():
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    dump = args[0]
    want = re.compile(args[1]) if len(args) > 1 else None
    show_all = '--all' in sys.argv
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    import graphs

    T = os.path.join(dump, 't')
    files = os.listdir(T)
    pre = 'metadata_terrain_gallows_'
    prefixes = {f[len(pre):].split('_master.tsi')[0] for f in files if f.endswith('_master.tsi')}
    prefixes |= {f[len(pre):].split('_graphs_')[0] for f in files if '_graphs_' in f}
    by = collections.defaultdict(list)
    for f in files:
        if f.startswith(pre):
            a = area_of(f[len(pre):], prefixes)
            if a:
                by[a].append(f)

    known = []
    cat = os.path.join(os.path.dirname(__file__), '..', '..', '..', 'Poe2Accessibility', 'catalog', 'map-hints.json')
    if os.path.exists(cat):
        for rows in json.load(open(cat, encoding='utf-8')).values():
            for r in rows:
                known += [r.get('match', '')] + [r.get('after', '')] + r.get('tiles', [])
    known = [k.lower() for k in known if k]

    tdt_tmd, tdt_et = {}, {}
    for f in glob.glob(os.path.join(dump, 'b', '*.tdt')):
        k = os.path.basename(f); ss = strs(f)
        tdt_tmd[k] = next((s for s in ss if s.lower().endswith('.tmd')), None)
        tdt_et[k] = {s.lower() for s in ss if s.lower().endswith('.et')}

    for a in sorted(by):
        if want and not want.search(a):
            continue
        if re.search(r'town|skybox|subscene', a):
            continue
        fs = by[a]
        # graphs
        G = []
        for f in fs:
            if re.search(r'_graphs_.*\.[td]gr$', f):
                p = graphs.parse(os.path.join(T, f))
                if p:
                    G.append((f.split('_graphs_')[1], p))
        # rooms: tag and placements
        rooms = {}
        for f in fs:
            if f.endswith('.arm') and '_rooms_' in f:
                L = lines(os.path.join(T, f))
                try:
                    n = int(L[1]); tag = L[2 + n + 2].strip().strip('"')
                    ets = {s.strip().strip('"') for s in L[2:2 + n] if s.strip().strip('"').endswith('.et')}
                except (ValueError, IndexError):
                    tag, ets = '', set()
                rooms[f.split('_rooms_')[1]] = (tag, ets, placements(os.path.join(T, f)))
        # tiles of the area's tile set: placements from their .tmd
        tiles = collections.defaultdict(list); tst = []
        for f in fs:
            if f.endswith('.tst'):
                for t in re.findall(r'"([^"]+\.tdt)"', open(os.path.join(T, f), encoding='utf-8-sig', errors='replace').read()):
                    k = t.lower().replace('/', '_'); tst.append(k)
                    tmd = tdt_tmd.get(k)
                    if tmd:
                        p = os.path.join(dump, 'tmd', tmd.lower().replace('/', '_'))
                        if os.path.exists(p):
                            tiles[t] = placements(p)
        if not rooms and not tiles:
            continue
        print(f'\n## {a}: {len(G)} graphs, {len(rooms)} rooms, {len(tiles)} tiles with placements')

        # 1. graph rule
        for et, joined, k in graph_rule(G):
            e = et.lower()
            W = [r[1] for r in rooms.values() if any(x.lower() == e for x in r[1])]
            O = [r[1] for r in rooms.values() if not any(x.lower() == e for x in r[1])]
            low = lambda r: {x.lower() for x in r}
            te = {e} if any(e in tdt_et.get(t, ()) for t in tst) else {
                x for r in W for x in low(r) if x != e and sum(x in low(q) for q in W) >= .6 * len(W)
                and sum(x in low(q) for q in O) <= .15 * max(1, len(O))}
            folders = collections.Counter('/'.join(t.split('metadata_terrain_')[-1].split('_')[:2]) for t in tst
                                          if tdt_et.get(t, set()) & te)
            print(f'  ground {et.split("/")[-1]} [{k}/{len(G)}] joins {", ".join(joined)}; rooms {len(W)}/{len(rooms)};'
                  f' tile edges {sorted(x.split("/")[-1] for x in te)[:3]}; tiles {dict(folders.most_common(3))}')

        # 2. candidates: model -> rooms/tiles holding it, yaws
        hold = collections.defaultdict(lambda: {'rooms': set(), 'tiles': set(), 'yaw': [], 'ot': set(), 'sets': []})
        for r, (tag, ets, P) in rooms.items():
            direct = collections.defaultdict(list)
            for x, y, yaw, ao, ot in P:
                if yaw is not None and (ao or ot) and STRONG.search(ao or ot) and not SKIP.search(ao or ot):
                    direct[folder(ao or ot)].append(yaw)
            for m, ys in direct.items():
                al = aligned(ys)
                if al and al[1] >= 0.85:
                    hold[m]['sets'].append(('room ' + r, len(ys), al[0], al[1]))
            for x, y, yaw, ao, ot in P:
                key = folder(ao or ot)
                h = hold[key]; h['rooms'].add((r, tag)); h['ot'].add(ot)
                if yaw is not None:
                    h['yaw'].append(yaw)
                if ao:
                    kids = children(dump, ao)
                    grp = collections.defaultdict(list)
                    for m, cy in kids:
                        hold[folder(m)]['rooms'].add((r, tag)); hold[folder(m)]['ot'].add(ot + ' (part of ' + base(ao) + ')')
                        if cy is not None:
                            grp[folder(m)].append(math.radians(cy) if abs(cy) > 6.3 else cy)
                    for m, ys in grp.items():
                        al = aligned(ys)
                        if al and al[1] >= 0.85:
                            hold[m]['sets'].append((base(ao), len(ys), al[0], al[1]))
        for t, P in tiles.items():
            for x, y, yaw, ao, ot in P:
                h = hold[folder(ao or ot)]; h['tiles'].add(t); h['ot'].add(ot)
        nroom = max(1, len(rooms))
        out = []
        for key, h in hold.items():
            if SKIP.search(key) and not h['sets']:
                continue
            share = len(h['rooms']) / nroom
            strong, weak = bool(STRONG.search(key)), bool(WEAK.search(key))
            if not (strong or weak or h['sets']) or (share > 0.35 and not h['sets']):
                continue
            if not show_all and any(k in key.lower() or key.lower().split('/')[-1] in k for k in known):
                continue
            tags = sorted({t for _, t in h['rooms'] if t})
            rel = node_relation(G, tags)
            ots = {o for o in h['ot'] if o}
            kind = 'T' if h['tiles'] and not h['rooms'] else ''.join(sorted({object_kind(dump, o.split(' (')[0]) for o in ots} or {'D'}))
            score = 3 * bool(h['sets']) + 2 * strong + weak + (1 if rel else 0) - (2 if share > 0.15 else 0)
            if score < 3:
                continue
            out.append((-score, key, kind, share, h, tags, rel, ots))
        for _, key, kind, share, h, tags, rel, ots in sorted(out, key=lambda o: (o[0], o[1]))[:12]:
            rs = sorted(r for r, _ in h['rooms'])
            print(f'  cue {key} [{kind}] rooms {len(rs)} ({share:.0%}): {", ".join(rs[:6])}{" ..." if len(rs) > 6 else ""}'
                  f'{"; tiles " + str(len(h["tiles"])) if h["tiles"] else ""}')
            if ots:
                print(f'      object {", ".join(sorted(ots)[:3])}')
            for s in h['sets'][:3]:
                print(f'      aligned set in {s[0]}: {s[1]} copies, axis {s[2]} deg in the composite, R={s[3]}')
            if rel:
                print(f'      graph nodes {"; ".join(rel)}')
            goal = next((r.split(' ')[0] for r in rel if 'path' in r), None)
            row = {'match': key.split('/')[-1], 'hint': base(key).lower(), 'goal': goal or '?'}
            print(f'      draft row {a}: {json.dumps(row)}')


def graph_rule(G):
    """(edge type, named nodes one piece of that ground joins in every graph having it, graphs having it).

    Names must share one connected piece of the ground in each graph (two separate stretches are no trail)."""
    cnt = collections.Counter(); pair = collections.defaultdict(collections.Counter)
    for _, (size, nodes, edges) in G:
        by = collections.defaultdict(list)
        for u, v, et, _ in edges:
            by[et].append((u, v))
        for et, es in by.items():
            cnt[et] += 1
            adj = collections.defaultdict(set)
            for u, v in es:
                if u < len(nodes) and v < len(nodes):
                    adj[u].add(v); adj[v].add(u)
            seen = set(); together = set()
            for s in adj:
                if s in seen:
                    continue
                comp = set(); st = [s]
                while st:
                    x = st.pop()
                    if x in comp:
                        continue
                    comp.add(x); st += adj[x]
                seen |= comp
                names = sorted({re.sub(r'_?(FI|I)$', '', nodes[x][2]) for x in comp if nodes[x][2]})
                together |= {(a, b) for i, a in enumerate(names) for b in names[i + 1:]}
            for pr in together:
                pair[et][pr] += 1
    out = []
    for et, k in cnt.items():
        if re.search(r'void|black|dungeon/rooms|deepwater|/tools/', et, re.I) or k < max(1, 0.6 * len(G)):
            continue
        prs = [pr for pr, v in pair[et].items() if v >= k]
        joined = sorted({n for pr in prs for n in pr})
        if prs and any(GOAL.search(a) or GOAL.search(b) for a, b in prs):
            out.append((et, joined, k))
    return out


def node_relation(G, tags):
    """For room tags named by graph nodes: how many graphs place one, and in how many it lies on the entrance-goal path."""
    if not tags or not G:
        return []
    res = []
    for tag in tags:
        has = on = 0
        for _, (size, nodes, edges) in G:
            idx = [i for i, n in enumerate(nodes) if n[2] and (n[2] == tag or n[2].lower() == tag.lower())]
            if not idx:
                continue
            has += 1
            adj = collections.defaultdict(set)
            for u, v, et, _ in edges:
                if 'void' in et.lower():
                    continue
                adj[u].add(v); adj[v].add(u)
            ent = [i for i, n in enumerate(nodes) if ENTRY.search(n[2] or '')]
            goals = [i for i, n in enumerate(nodes) if re.search(r'boss', n[2] or '', re.I)]
            if ent and goals and any(i in path(adj, ent[0], goals[0]) for i in idx):
                on += 1
        if has:
            res.append(f'{tag} in {has}/{len(G)} graphs, on the entrance-boss path in {on}')
    return res


def path(adj, s, t):
    prev = {s: None}; q = [s]
    for x in q:
        if x == t:
            break
        for y in adj[x]:
            if y not in prev:
                prev[y] = x; q.append(y)
    out = set(); x = t if t in prev else None
    while x is not None:
        out.add(x); x = prev[x]
    return out


if __name__ == '__main__':
    main()
