"""Title-card trigger geometry: marker x,y in its room, room size, radius (scratchpad out/titlecards.tsv from
tools/research/subzones). py -I titlegeo.py <scratchpad>"""
import csv,re,os,sys
S=sys.argv[1]
rows=list(csv.DictReader(open(f'{S}/out/titlecards.tsv',encoding='utf-8'),delimiter='\t'))
def size(room):
    p=f'{S}/d/t/{room}.arm'
    if not os.path.exists(p): return None
    for l in open(p,encoding='utf-8-sig',errors='replace'):
        if l.startswith('k '): w,h=map(int,l.split()[1:3]); return w*23,h*23
out=[]
for r in rows:
    rad=float(r['radius']) if r['radius'] not in ('','None') else 0
    for rp in (r['rooms(room@x,y)'] or '').split(';'):
        if '@' not in rp: continue
        room,xy=rp.split('@'); x,y=map(float,xy.split(','))
        s=size(room)
        if not s: continue
        W,H=s; edge=min(x,y,W-x,H-y)
        out.append((r['area'],r['object'][:38],rad,round(x),round(y),W,H,round(edge),room.split('_rooms_')[-1][:30]))
        break
for o in sorted(out): print(*o,sep='\t')
import statistics
print('n',len(out),'radius median',statistics.median(o[2] for o in out),'room min side median',statistics.median(min(o[5],o[6]) for o in out),'edge dist median',statistics.median(o[7] for o in out))
print('radius>edge dist (circle crosses room edge):',sum(o[2]>o[7] for o in out),'radius > half min side:',sum(o[2]>min(o[5],o[6])/2 for o in out))
