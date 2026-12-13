import sys, numpy as np
from PIL import Image
im=np.asarray(Image.open(sys.argv[1]).convert('RGB')).astype(int)
x0,y0,x1,y1=[int(v) for v in sys.argv[2].split(',')]
sub=im[y0:y1,x0:x1]
R,G,B=sub[...,0],sub[...,1],sub[...,2]
m=(B>115)&(G>85)&(B-R>60)&(G-R>35)&(B>G)
ys,xs=np.nonzero(m)
print('pixels',len(xs))
out=np.zeros_like(sub); out[m]=255
Image.fromarray(out.astype(np.uint8)).save(sys.argv[3])
np.save(sys.argv[3]+'.npy',np.stack([xs+x0,ys+y0],1))
