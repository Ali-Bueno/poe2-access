"""Room-borne cues: what a campaign room file (.arm) draws that could be positioned once RoomMatcher places its room.

    py -I roomcues.py <dump> <rooms.json> [area regex]

<dump> is the flat dump of tools/research/topology/cues.py (t/ = gallows act text files). For every campaign room it reads
the decals (`x y rot 0 scale "Metadata/Decals/*.atlas" "name"`, x/y in world units from the room's corner, 250 a tile of
23 cells), the placed models and objects, and estimates whether the run-time matchers could place the room:
  tiles  - sub-tiles with an edge or tag (coverage.py's estimate; the extractor wants 40 comparable cells, or 12 and a
           distinctive tile);
  ents   - entity objects RoomObjectMatcher can use (Chests/NPC/QuestObjects/Shrines/MiscellaneousObjects non-doodad/area
           Objects, no Title classes, no monsters);
  cat    - a rooms.json room of the same set, width and height exists (already matched today, under some label).
Prints, per area, the rooms holding trail-like decals and the rooms holding the named item-3 cues.
"""
import collections, json, math, os, re, sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'rooms'))
import arm  # noqa: E402

CELL = 23 / 250
TRAIL_DECAL = re.compile(r'bloodtrail|foot|drag|streak|line|scratch|directional|straight|curve', re.I)
ENT = re.compile(r'"(Metadata/(?:Chests|NPC|MiscellaneousObjects/(?!Doodad)|Terrain/[^"]*/Objects|QuestObjects|Shrines)[^"]*)"')
HELPER = re.compile(r'Title$|MapPin|Marker|PatrolPath|Audio|/Doodad|Sector|Flow|CameraZoom|Monsters|LightController|Smashable', re.I)
CUES = {
    'forgeway (G3_6_1)': ('act3_3_6_1', re.compile(r'Forgeway\.et', re.I)),
    'pillar rooms (G2_8)': ('act2_2_8', re.compile(r'PillarRooms\.et', re.I)),
    'gothic ledge (P1_4)': ('interlude_part1_p1_4', re.compile(r'gothic_building_ledge_edge\.et', re.I)),
    'glyph rails (G3_2_2)': ('act3_3_2_2', re.compile(r'Glyph_?rail', re.I)),
    'stuck weapons (P2_2)': ('interlude_part2_p2_2', re.compile(r'StuckWeapons|ArenaDebris/Spear', re.I)),
    'stuck weapons (P2_5)': ('interlude_part2_p2_5', re.compile(r'StuckWeapons|ArenaDebris/Spear', re.I)),
    'floor seals (P2_3)': ('interlude_part2_p2_3', re.compile(r'FloorSeals', re.I)),
    'rail segments (Act 4)': ('act4_4_', re.compile(r'RailSegment|PrecursorCentipedeTrainTrack', re.I)),
    'corpse pile (G2_1)': ('act2_2_1', re.compile(r'CorpsePile', re.I)),
}


def room_info(path):
    r = arm.parse(path)
    k1 = big = 0
    for row in r['grid']:
        for e in row:
            if e[0] != 'k':
                continue
            t = e[1]
            if t[0] * t[1] == 1 and (any(t[2:6]) or t[22]):
                k1 += 1
            elif t[0] * t[1] > 1:
                big += 1
    rest = r['rest']
    ents, decals, models = [], [], []
    for line in rest:
        q = re.findall(r'"([^"]*)"', line)
        if not q:
            continue
        nums = line.split('"')[0].split()
        if any(s.endswith('.atlas') for s in q):
            try:
                x, y, rot = float(nums[0]), float(nums[1]), float(nums[2])
            except (ValueError, IndexError):
                continue
            atlas = next(s for s in q if s.endswith('.atlas'))
            decals.append((atlas.split('/')[-1], q[-1], round(x * CELL), round(y * CELL), rot))
            continue
        m = ENT.search(line)
        if m and not HELPER.search(m.group(1)) and len(nums) >= 2:
            ents.append(m.group(1))
        try:
            models.append((float(nums[0]), float(nums[1]), ' '.join(q)))
        except (ValueError, IndexError):
            pass
    return dict(label=r['label'], W=r['W'], H=r['H'], k1=k1, big=big, ents=ents, decals=decals, models=models,
                strings=r['strings'])


def main():
    dump, catalog = sys.argv[1], sys.argv[2]
    rx = re.compile(sys.argv[3]) if len(sys.argv) > 3 else None
    cat = json.load(open(catalog, encoding='utf-8'))
    known = collections.defaultdict(set)
    for room in cat['rooms']:
        known[(room['set'].lower(), room['w'], room['h'])].add(room['label'])
    t = os.path.join(dump, 't')
    rooms = {}
    for f in sorted(os.listdir(t)):
        if not f.endswith('.arm') or '_rooms_' not in f:
            continue
        if rx and not rx.search(f):
            continue
        try:
            rooms[f] = room_info(os.path.join(t, f))
        except Exception:
            continue
    print(f'{len(rooms)} campaign room files read')

    def placeable(f, i):
        area = f[len('metadata_terrain_'):].split('_rooms_')[0].lower()   # gallows_act2_2_1
        tiles = 'tiles' if i['k1'] >= 12 else ''
        ents = f'ents{len(i["ents"])}' if len(i['ents']) >= 2 else ''
        labels = set()
        for (st, w, h), ls in known.items():
            if w == i['W'] and h == i['H'] and area == st.replace('/', '_'):
                labels |= ls
        return '+'.join(x for x in (tiles, ents) if x) or 'no', sorted(labels)

    print('\n== Rooms with decals that could draw a line (atlas: name x count; cells from the room corner)')
    for f, i in rooms.items():
        tr = [d for d in i['decals'] if TRAIL_DECAL.search(d[0] + ' ' + d[1])]
        if not tr:
            continue
        kinds = collections.Counter(f'{d[0].replace(".atlas", "")}:{d[1]}' for d in tr)
        xs = [d[2] for d in tr]; ys = [d[3] for d in tr]
        how, labels = placeable(f, i)
        print(f'{f[len("metadata_terrain_gallows_"):-4]}  {i["W"]}x{i["H"]} label "{i["label"]}"  match {how} cat {labels or "-"}')
        print(f'    {dict(kinds)}  spread x {min(xs)}..{max(xs)} y {min(ys)}..{max(ys)} of {i["W"] * 23}x{i["H"] * 23}')

    print('\n== Named item-3 cues: rooms holding them')
    for name, (area, pat) in CUES.items():
        hits = []
        for f, i in rooms.items():
            if area not in f:
                continue
            n = sum(1 for s in i['strings'] if pat.search(s)) + sum(1 for m in i['models'] if pat.search(m[2]))
            if n:
                hits.append((f, i, n))
        if not hits:
            print(f'{name}: no room'); continue
        c = collections.Counter(placeable(f, i)[0] != 'no' for f, i, _ in hits)
        incat = sum(1 for f, i, _ in hits if placeable(f, i)[1])
        print(f'{name}: {len(hits)} rooms, placeable (estimate) {c[True]}, a same-size room in rooms.json {incat}')
        for f, i, n in hits[:40]:
            how, labels = placeable(f, i)
            print(f'    {f.split("_rooms_")[1][:-4]:40} {i["W"]}x{i["H"]} hits {n:3} match {how:10} cat {",".join(labels)[:60] or "-"}')


if __name__ == '__main__':
    main()
