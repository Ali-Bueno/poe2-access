"""Check that side letters in gallows graph file names match node geometry (graph frame).
usage: py -I graph_side_letters.py <dump t dir>"""
import sys,glob,re,os,math,collections
import os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'topology'))
from graphs import parse
T=sys.argv[1]
def side(dx,dy,ynorth):
    dy=dy*ynorth
    if abs(dx)>=abs(dy): return 'e' if dx>0 else 'w'
    return 'n' if dy>0 else 's'
# (folder, file regex, [(letter index, node name regex)])
SPECS=[('act1_1_2',r'felling_([nesw])_([nesw])_([nesw])\.',[(1,'^town'),(2,'^mud_entrance'),(3,'^exit_woods')]),
       ('act1_1_4',r'oldforest_([nesw])_([nesw])\.',[(1,'^clearfell'),(2,'^redvale')]),
       ('act1_1_11',r'huntinggrounds([nesw])_([nesw])\.',[(1,'^entrance_graveyard'),(2,'^entrance_villageroad')])]
for fo,rx,sp in SPECS:
  for yn in (1,-1):
    ok=tot=0; bad=[]
    for f in glob.glob(f'{T}/metadata_terrain_gallows_{fo}_graphs_*.?gr'):
        m=re.search(rx,os.path.basename(f))
        if not m: continue
        size,nodes,_=parse(f)
        cx=(min(n[0] for n in nodes)+max(n[0] for n in nodes))/2; cy=(min(n[1] for n in nodes)+max(n[1] for n in nodes))/2
        for li,nr in sp:
            c=[n for n in nodes if re.search(nr,n[2] or '',re.I)]
            if not c: continue
            tot+=1
            if side(c[0][0]-cx,c[0][1]-cy,yn)==m.group(li): ok+=1
            else: bad.append((os.path.basename(f).split('_graphs_')[1],li))
    print(fo,'y_north=%+d'%yn,'letters matching node side:',ok,'/',tot,bad[:4])
