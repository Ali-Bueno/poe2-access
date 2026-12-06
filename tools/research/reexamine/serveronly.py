"""Server-only (never sent) area objects placed in campaign rooms: the ones a placed room could still locate.

    py -I serveronly.py <dump>
"""
import collections, os, re, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'topology'))
import cues  # noqa: E402

dump = sys.argv[1]
t = os.path.join(dump, 't')
SKIP = re.compile(r'Title$|Controller|Spawner|Sector|Marker_?Pin|Audio|Light|Flow|Patrol|Camera|Blocker|Trigger|Fade|Cascade|'
                  r'LeapTarget|MoveSector|QuestFlag|Ramp|LowerHeight|Rule|Timer|Daemon|Waypoint|Checkpoint', re.I)
by = collections.defaultdict(set)
for f in os.listdir(t):
    if not (f.endswith('.arm') and '_rooms_' in f):
        continue
    for x, y, yaw, ao, ot in cues.placements(os.path.join(t, f)):
        if not ot or '/Objects/' not in ot or SKIP.search(ot):
            continue
        if cues.object_kind(dump, ot) == 'S':
            by[ot].add(f.split('_rooms_')[1][:-4])
for ot, rooms in sorted(by.items()):
    print(f'{ot}  rooms {len(rooms)}: {", ".join(sorted(rooms)[:5])}')
