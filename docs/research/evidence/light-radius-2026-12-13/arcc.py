import sys, numpy as np
from scipy.optimize import least_squares
P=np.load(sys.argv[1]).astype(float)
a,b=94.1,78.2
x0,x1,y0,y1=[float(v) for v in sys.argv[2].split(',')]
Q=P[(P[:,0]>=x0)&(P[:,0]<=x1)&(P[:,1]>=y0)&(P[:,1]<=y1)]
f=lambda c: np.hypot((Q[:,0]-c[0])/a,(Q[:,1]-c[1])/b)-1
r=least_squares(f,[float(sys.argv[3]),700])
print(len(Q),'center %.1f %.1f sd %.2f'%(r.x[0],r.x[1],np.std(f(r.x))*a))
