import sys, numpy as np
from scipy.optimize import least_squares
P=np.load(sys.argv[1]).astype(float)
cx0,cy0,rmin=[float(v) for v in sys.argv[2].split(',')]
d=np.hypot(P[:,0]-cx0,P[:,1]-cy0); P=P[d>rmin]
def res(p):
    cx,cy,a,b=p
    return np.hypot((P[:,0]-cx)/a,(P[:,1]-cy)/b)-1
r=least_squares(res,[cx0,cy0,90,75],loss='soft_l1',f_scale=0.02)
cx,cy,a,b=r.x
e=res(r.x)*a
print('n',len(P),'cx %.1f cy %.1f a %.1f b %.1f b/a %.3f resid_px_sd %.2f'%(cx,cy,a,b,b/a,np.std(e)))
