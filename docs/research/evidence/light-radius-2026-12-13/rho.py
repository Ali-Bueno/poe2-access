import sys, numpy as np
P=np.load(sys.argv[1]).astype(float)
cx,cy,q=1279.9,699.5,0.831
sel=eval(sys.argv[2]) if len(sys.argv)>2 else None
x,y=P[:,0],P[:,1]
m=np.ones(len(P),bool) if sel is None else sel(x,y)
r=np.hypot(x[m]-cx,(y[m]-cy)/q)
print('n',m.sum(),'rho median %.1f p10 %.1f p90 %.1f'%(np.median(r),np.percentile(r,10),np.percentile(r,90)))
h,e=np.histogram(r,bins=np.arange(70,140,2)); print(' '.join(f'{int(a)}:{b}' for a,b in zip(e,h) if b))
