import sys; sys.path.insert(0,sys.argv[1]); import png,numpy as np
from collections import deque
a=png.read(sys.argv[2]).astype(np.float64)/255; A=a[...,3]; h,w=A.shape
print('partial alpha rows', [(y,int((A[y]>0).sum()),int(((A[y]>0)&(A[y]<1)).sum())) for y in (0,100,400,500,560,640,700,900,1300)])
# en buyuk bagli parca
m=A>.35; keep=np.zeros_like(m); q=deque([(1300,378)]); keep[1300,378]=1
while q:
    y,x=q.popleft()
    for Y,X in((y+1,x),(y-1,x),(y,x+1),(y,x-1)):
        if 0<=Y<h and 0<=X<w and m[Y,X] and not keep[Y,X]: keep[Y,X]=1; q.append((Y,X))
# icerdeki kucuk delikleri doldur (4px alti tek tuk)
n=lambda k:sum(np.roll(np.roll(k,i,0),j,1) for i in(-1,0,1) for j in(-1,0,1))
near=n(keep.astype(int))>0
out=np.where(near,A,0); out[750:]=1
iso=n((out>.5).astype(int)); out[(iso<=2)]=0
rgb=a[...,:3]*out[...,None]
im=np.dstack([rgb,out])[508:]
def up(I,ax):
    n0=I.shape[ax]; N=n0*2; s=(np.arange(N)+.5)/2-.5; b=np.floor(s).astype(int); r=0; W=0
    for k in range(-2,4):
        d=s-(b+k); wt=np.sinc(d)*np.sinc(d/3)*(abs(d)<3); sh=[1]*3; sh[ax]=N; wt=wt.reshape(sh)
        r=r+np.take(I,np.clip(b+k,0,n0-1),ax)*wt; W=W+wt
    return r/W
u=up(up(im,0),1)
def blur(I):
    for ax in(0,1):
        P=np.pad(I,[(2,2) if i==ax else (0,0) for i in range(3)],mode='edge'); g=[.06,.24,.4,.24,.06]
        I=sum(np.take(P,np.arange(I.shape[ax])+k,ax)*g[k] for k in range(5))
    return I
u=u+.55*(u-blur(u)); al=np.clip(u[...,3],0,1); al=np.clip((al-.12)/.8,0,1)
al=al*al*(3-2*al); c=np.clip(u[...,:3]/np.maximum(u[...,3:],.05),0,1)
# seffaf kenarlara komsu rengi yay (acik/koyu hale olmasin)
known=al>.6; col=np.where(known[...,None],c,0); kn=known.astype(float)
for _ in range(10):
    s=sum(np.roll(np.roll(col*kn[...,None],i,0),j,1) for i in(-1,0,1) for j in(-1,0,1)); k=n(kn)
    new=(kn==0)&(k>0); col[new]=(s[new]/k[new][:,None]); kn[new]=1
print(u.shape,al.min(),al.max()); png.write(sys.argv[3],(np.dstack([col,al])*255+.5).astype(np.uint8))
