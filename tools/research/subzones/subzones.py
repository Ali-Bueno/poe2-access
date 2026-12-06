"""Title cards and named sub-zones of every campaign area -> JSON/TSV (re-run after each patch).

Usage: python -I subzones.py <dump> <out dir>
<dump> holds what tools/research/gamedata/dumper writes (see run.sh next to this file):
  ot/   every metadata/**/*.ot   (EXTS=.ot)
  arm/  metadata/terrain/{gallows,maps,interlude} rooms  (EXTS=.arm)
  dat/  data_balance_{clientstrings,clientstrings2,worldareas,minimapicons}.datc64 and the spanish_ ones (BIN=1)
  all.txt  every bundled path (LIST=1)  [optional: used to count Act 5/6 files]
Needs the dat schema only for the column offsets hard-coded below (ClientStrings Id/Text at 0/8, WorldAreas Id/Name/Act at 0/8/16).
Writes: titlecards.json (one record per ShowTitleCard object + its rooms), titlecards.tsv, areas.json, rooms-named.tsv
"""
import sys, os, re, json, struct, glob, collections

def table(path):
    d = open(path, 'rb').read()
    n = struct.unpack('<I', d[:4])[0]
    m = d.find(b'\xbb' * 8, 4)
    w = (m - 4) // n if n else 0
    var = d[m:]
    def s(off):
        o = struct.unpack_from('<Q', off)[0] if isinstance(off, bytes) else off
        e = o
        while var[e:e+2] != b'\0\0' or (e - o) % 2: e += 1
        return var[o:e].decode('utf-16-le')
    def rows():
        for i in range(n):
            yield d[4 + i*w: 4 + (i+1)*w]
    return n, w, rows, s

def two_strings(files):
    out = {}
    for f in files:
        if not os.path.exists(f): continue
        n, w, rows, s = table(f)
        for r in rows():
            try: out[s(struct.unpack_from('<Q', r, 0)[0])] = s(struct.unpack_from('<Q', r, 8)[0])
            except Exception: pass
    return out

KEPT = re.compile(r'^Metadata/(Chests|NPC|QuestObjects|Shrines)/|^Metadata/MiscellaneousObjects/(?!MapPin|Marker|PatrolPath|Audio)|^Metadata/Terrain/.*/Objects/', re.I)

def head(lines):
    try:
        n = int(lines[1]); h = lines[2+n:2+n+6]
        k = h[4].split()
        return {'label': h[2].strip().strip('"'), 'w': int(k[1]), 'h': int(k[2])}
    except Exception: return {'label': None, 'w': None, 'h': None}

def ents(lines):
    # entity-like classes the mod's RoomObjectMatcher can anchor on (title objects themselves excluded: server-only)
    c = 0
    for ln in lines:
        m = re.match(r'\s*-?\d+\s+-?\d+\s.*"Metadata/[^"]+\.ao"\s+"(Metadata/[^"]+)"', ln)
        if m and KEPT.search(m.group(1)) and not m.group(1).lower().endswith('title'): c += 1
    return c

def main(dump, out):
    os.makedirs(out, exist_ok=True)
    dat = os.path.join(dump, 'dat')
    en = two_strings([f'{dat}/data_balance_clientstrings.datc64', f'{dat}/data_balance_clientstrings2.datc64'])
    es = two_strings([f'{dat}/data_balance_spanish_clientstrings.datc64', f'{dat}/data_balance_spanish_clientstrings2.datc64'])
    areas = {}
    for lang, f in (('en', 'data_balance_worldareas.datc64'), ('es', 'data_balance_spanish_worldareas.datc64')):
        p = f'{dat}/{f}'
        if not os.path.exists(p): continue
        n, w, rows, s = table(p)
        for r in rows():
            i = s(struct.unpack_from('<Q', r, 0)[0]); nm = s(struct.unpack_from('<Q', r, 8)[0])
            a = areas.setdefault(i, {'id': i, 'act': struct.unpack_from('<i', r, 16)[0]})
            a[lang] = nm
    json.dump(areas, open(f'{out}/areas.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=0)

    # title objects: any .ot with ShowTitleCard
    cards = {}
    for f in glob.glob(f'{dump}/ot/*.ot'):
        t = open(f, encoding='utf-8-sig', errors='replace').read().replace('\ufeff', '')
        m = re.search(r'ShowTitleCard\(\s*(\w+)\s*,\s*(\w+)\s*\)', t)
        if not m: continue
        path = os.path.basename(f)[:-3]
        rad = re.search(r'^\s*radius\s*=\s*([\d.]+)', t, re.M)
        cond = re.search(r'^\s*condition\s*=\s*"([^"]*)"', t, re.M)
        flag = re.search(r'^\s*disable_quest_flag\s*=\s*"([^"]*)"', t, re.M)
        cflag = re.search(r'/\*\s*disable_quest_flag\s*=\s*"([^"]*)"', t)
        eflag = re.search(r'^\s*enable_quest_flag\s*=\s*"([^"]*)"', t, re.M)
        cards[path] = {
            'object': path, 'title': m.group(1), 'subtitle': m.group(2),
            'en': en.get(m.group(1)), 'es': es.get(m.group(1)),
            'subEn': en.get(m.group(2)), 'subEs': es.get(m.group(2)),
            'radius': float(rad.group(1)) if rad else None,
            'condition': cond.group(1) if cond else None,
            'disableFlag': flag.group(1) if flag else None,
            'disableFlagCommented': cflag.group(1) if cflag else None,
            'enableFlag': eflag.group(1) if eflag else None,
            'serverOnly': 'server_only = true' in t, 'rooms': []}
    # objects are keyed by lowercase class path tail; match against room object lines
    byclass = {}
    for c in cards.values():
        byclass[c['object']] = c
    named = []
    for f in glob.glob(f'{dump}/arm/*.arm'):
        base = os.path.basename(f)[:-4]
        try: lines = open(f, encoding='utf-8-sig', errors='replace').read().replace('\ufeff', '').split('\n')
        except Exception: continue
        room = base
        for ln in lines:
            m = re.match(r'\s*(-?\d+)\s+(-?\d+)\s.*"(Metadata/[^"]+\.ao)"\s+"(Metadata/[^"]+)"', ln)
            if not m: continue
            key = 'metadata_' + m.group(4)[len('Metadata/'):].lower().replace('/', '_')
            c = byclass.get(key)
            if c: c['rooms'].append({'room': room, 'x': int(m.group(1)), 'y': int(m.group(2)), **head(lines), 'entityObjects': ents(lines)})
    # area of each title object / room: folder after gallows/ or interlude/
    def area_of(name):
        m = re.match(r'metadata_terrain_gallows_(act\d+(?:_interlude)?)_([\w]+?)_(?:objects|rooms)_', name)
        if m:
            g = m.group(2).upper().replace('TOWN', 'town')
            cand = ['G' + g, g, 'G' + g + '_1', 'G' + g + 'a']
            for c in cand:
                if c in areas: return c
            return m.group(1) + '/' + m.group(2)
        m = re.match(r'metadata_terrain_(maps|gallows_leagues|gallows_endgame)_([a-z0-9_]+?)_objects_', name)
        return (m.group(1) + '/' + m.group(2)) if m else ''
    for c in cards.values():
        c['area'] = area_of(c['object']); a = areas.get(c['area'])
        c['areaName'] = a.get('en') if a else None
        c['act'] = a['act'] if a else None
    arr = sorted(cards.values(), key=lambda c: (c['area'], c['object']))
    json.dump(arr, open(f'{out}/titlecards.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    with open(f'{out}/titlecards.tsv', 'w', encoding='utf-8') as o:
        o.write('area\tareaName\tobject\ten\tes\tsubEn\tradius\tcond\tdisableFlag\trooms(room@x,y)\n')
        for c in arr:
            o.write('\t'.join(str(x) for x in (c['area'], c['areaName'], c['object'].split('_objects_')[-1], c['en'], c['es'], c['subEn'], c['radius'], c['condition'], c['disableFlag'] or ('/*' + c['disableFlagCommented'] + '*/' if c['disableFlagCommented'] else ''), ';'.join(f"{r['room']}@{r['x']},{r['y']}" for r in c['rooms']))) + '\n')
    # every TitleCard* string, placed or not (new acts show up here first)
    placed = {c['title'] for c in arr} | {c['subtitle'] for c in arr}
    un = sorted(k for k in en if k.startswith('TitleCard') and k not in placed)
    json.dump({k: {'en': en[k], 'es': es.get(k)} for k in un}, open(f'{out}/titlecard-strings-unplaced.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    # human-meaningful room names: header label (3rd header line after the string table) + file names with a place word
    words = re.compile(r'(?<![a-z])(camp|campsite|outpost|shrine|ruins?|graves?|graveyard|crypt|tomb|rest|campfire|bonfire|bridge|well|village|tower|temple|altar|statue|hideout|settlement|landmark|oasis|fort|gate|market|bazaar)(?![a-z])', re.I)
    wc = collections.Counter()
    with open(f'{out}/rooms-named.tsv', 'w', encoding='utf-8') as o:
        o.write('area_folder\troom\tword\n')
        for f in sorted(glob.glob(f'{dump}/arm/*.arm')):
            b = os.path.basename(f)[:-4]
            m = re.match(r'metadata_terrain_(gallows_act\d+(?:_interlude)?_\w+?|interlude_part\d_p\d_\d+|maps_\w+?)_rooms_(.*)', b)
            if not m: continue
            w = words.search(m.group(2))
            if w:
                o.write(f'{m.group(1)}\t{m.group(2)}\t{w.group(1).lower()}\n'); wc[w.group(1).lower()] += 1
    mi = f'{dat}/data_balance_minimapicons.datc64'
    if os.path.exists(mi):
        n, w, rows, st = table(mi)
        ids = [st(struct.unpack_from('<Q', r, 0)[0]) for r in rows()]
        lm = [i for i in ids if re.search(r'Landmark|Camp|Shrine', i) and not i.endswith('Inactive')]
        json.dump(lm, open(f'{out}/minimap-landmark-icons.json', 'w'), indent=0)
    allp = os.path.join(dump, 'all.txt')
    if os.path.exists(allp):
        cnt = collections.Counter()
        for p in (l.strip() for l in open(allp, encoding='utf-8', errors='replace')):
            m = re.search(r'(?:^|/)(act[56]\w*|g[56]_\w+|[56]_(?:town|\d+\w*))(?:/|$)', p.lower())
            if m and p.startswith('metadata/terrain'): cnt[p.split('/')[2] + '/' + p.split('/')[3] + '/' + p.split('/')[4]] += 1
        json.dump(cnt, open(f'{out}/act56-terrain-files.json', 'w'), indent=0)
        print('act5/6 terrain files:', sum(cnt.values()))
    print(len(arr), 'title objects;', sum(1 for c in arr if c['rooms']), 'placed in a room;', len(un), 'unplaced TitleCard strings')
    print('named-room words:', dict(wc.most_common()))
    for a in sorted(areas.values(), key=lambda a: a['id']):
        if re.match(r'G[56]_', a['id']): print('area', a['id'], a.get('en'))

if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2])
