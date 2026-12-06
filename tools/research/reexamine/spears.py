"""Vastiri spears: per corpse-pile model the spears' raised-end direction in the pile frame (R(a)(0,-1), radians), and the
bearing pointer node -> boss node in every G2_1 graph (grid frame). py -I spears.py <dump>"""
import re,math,glob,sys,os
d=sys.argv[1]
# 1) per-cluster spear butt direction in pile frame: model forward (0,-1) has the high end (mesh: top at local y=-32)
for n in (1,2,3):
    t=open(f'{d}/ao/metadata_terrain_doodads_desert_desertbodies_deadbodypilecluster_0{n}.ao',encoding='utf-8',errors='replace').read()
    angs=[]; xs=[]
    for m in re.finditer(r'stuck_rust_spear\.ao"\s*attached_object_translation = "([-\d.]+) ([-\d.]+) [-\d.]+"\s*attached_object_rotation = "[-\d.]+ [-\d.]+ ([-\d.]+)"',t):
        x,y,r=map(float,m.groups()); v=(math.sin(r),-math.cos(r)); angs.append(math.atan2(v[1],v[0])); xs.append((x,y))
    c=sum(math.cos(a) for a in angs)/len(angs); s=sum(math.sin(a) for a in angs)/len(angs)
    # footsteps
    fx=[tuple(map(float,m.groups())) for m in re.finditer(r'Footsteps0\d\.ao"\s*attached_object_translation = "([-\d.]+) ([-\d.]+)',t)]
    print(f'cluster {n}: {len(angs)} spears, butt dir mean {math.degrees(math.atan2(s,c)):.0f} deg (R {math.hypot(c,s):.2f}); spears at x {min(p[0] for p in xs):.0f}..{max(p[0] for p in xs):.0f}; footsteps {fx}')
# 2) graph bearings pointer -> boss, grid frame (x right, y down), deg
for f in sorted(glob.glob(f'{d}/t/metadata_terrain_gallows_act2_2_1_graphs_vastirioutskirts_n_0*.tgr')):
    L=open(f,encoding='utf-8-sig',errors='replace').read().split('\n')
    nodes={}
    for l in L:
        m=re.match(r'(\d+) (\d+) \d+ (?:\d+ )*"([^"]*)" (\S+)',l)
        if m and m.group(3): nodes.setdefault(m.group(3),[]).append((int(m.group(1)),int(m.group(2)),m.group(4)))
    bx,by,_=nodes['boss'][0]; ex,ey,_=nodes['entrance1'][0]
    out=[]
    for k in sorted(x for x in nodes if x.startswith('pointer')):
        x,y,r=nodes[k][0]; out.append(f'{k}{r}:{math.degrees(math.atan2(by-y,bx-x)):.0f}')
    print(os.path.basename(f)[-8:-4], 'boss', (bx,by), ' '.join(out), ' entrance->boss', round(math.degrees(math.atan2(by-ey,bx-ex))))
