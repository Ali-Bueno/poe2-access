"""Lean of a fixed mesh (.fmt v9, 28-byte vertices after the u16 index list): which end is up (-z). py -I fmtlean.py <file.fmt>"""
import struct,sys
b=open(sys.argv[1],'rb').read()
ic=struct.unpack('<I',b[0x38:0x3C])[0]; vc=struct.unpack('<I',b[0x30:0x34])[0]
st=0x3C+ic*2
for stride in (16,20,24,28):
  P=[struct.unpack('<3f',b[st+i*stride:st+i*stride+12]) for i in range(vc)]
  inb=sum(1 for x,y,z in P if -13.2<=x<=13.2 and -54.6<=y<=55.6 and -129.4<=z<=66.8)
  print(stride,inb)
  if inb==vc:
    n=len(P); my=sum(p[1] for p in P)/n; mz=sum(p[2] for p in P)/n
    cov=sum((p[1]-my)*(p[2]-mz) for p in P)/n
    top=sorted(P,key=lambda p:p[2])[:5]; bot=sorted(P,key=lambda p:p[2])[-5:]
    print(' cov(y,z)',cov,' top(z min)',[tuple(round(v,1) for v in p) for p in top],' bottom',[tuple(round(v,1) for v in p) for p in bot])
