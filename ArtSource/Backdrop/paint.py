import sys; D=sys.argv[1]; sys.path.insert(0,D); import png,numpy as np
R=png.read(D+'/ref.png')[...,:3].astype(np.float64); HZ=323
def blur(I,s,axes=(0,1)):
    r=int(3*s); k=np.exp(-.5*(np.arange(-r,r+1)/s)**2); k/=k.sum()
    for ax in axes:
        p=[(0,0)]*I.ndim; p[ax]=(r,r); P=np.pad(I,p,mode='edge'); I=np.apply_along_axis(lambda v:np.convolve(v,k,'valid'),ax,P)
    return I
def up(I,f):
    for ax in(0,1):
        n0=I.shape[ax]; N=int(round(n0*f)); s=(np.arange(N)+.5)/f-.5; b=np.floor(s).astype(int); r=0; W=0
        for k in range(-2,4):
            d=s-(b+k); w=np.sinc(d)*np.sinc(d/3)*(abs(d)<3); sh=[1]*3; sh[ax]=N; w=w.reshape(sh); r=r+np.take(I,np.clip(b+k,0,n0-1),ax)*w; W=W+w
        I=r/W
    return I
smooth=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
# --- deniz: satir satir taban rengi + ayrinti
Hh=236; sea=R[HZ+1:HZ+1+Hh]; base=np.zeros((Hh,3))
for y in range(Hh):
    c=sea[y,150:640] if y<120 else np.vstack([sea[y,60:150],sea[y,520:600]]) if y<205 else base[204:205]
    base[y]=np.median(c,0) if y<205 else base[204]
base=blur(base[:,None,:],5,(0,))[:,0]
det=sea-base[:,None]
low=blur(det[:,125:655],45,(1,)); low=blur(low,5,(0,)); det[:128,125:655]-=.8*low[:128]
W=1120; P=np.zeros((Hh,W,3)); wt=np.zeros((Hh,W,1))
def paste(sx0,sx1,sy0,sy1,dx,dy=0,fx=26,ft=16,fb=1,flip=False,over=True,gain=1):
    global P
    p=det[sy0:sy1,sx0:sx1]*gain; h,w=p.shape[:2]
    if flip:p=p[:,::-1]
    X=np.arange(w);Y=np.arange(h); m=smooth(0,fx,X)*smooth(0,fx,w-1-X); 
    v=(smooth(0,ft,Y) if ft>1 else np.ones(h))*(smooth(0,fb,h-1-Y) if fb>1 else np.ones(h)); m=(m[None]*v[:,None])[...,None]
    a=max(0,dx);b=min(W,dx+w); s=slice(a-dx,b-dx); yy=slice(sy0+dy,sy0+dy+h); P[yy,a:b]=P[yy,a:b]*(1-m[:,s])+p[:,s]*m[:,s]
# ust kusak: temiz 128..655 (ufukta adalar/gemi yansimasi y<6 atlanir)
top=128
paste(150,655,0,top,-30,ft=1,fb=1); paste(150,655,0,top,430,ft=1,fb=1); paste(150,500,0,top,880,ft=1,fb=1)
# alt kusak: ortasi guverte ve tahtanin arkasinda; sakin su, kenarlarda kopuklu dalga
P[122:206]=0
[paste(a,b,40,126,x,dy=78,ft=9) for a,b,x in((150,500,-20),(300,655,300),(150,500,620),(300,655,860))]
paste(474,655,112,192,905,ft=18,fb=14); paste(474,655,112,192,40,dy=9,ft=18,fb=14,flip=True); paste(48,166,132,206,1035,dy=6,ft=14,fb=14,fx=36); paste(48,166,132,206,-42,dy=4,ft=14,fb=14,fx=30)
# en alt: yukaridan yansitilip uzatilir (kupestenin arkasinda kalir)
for y in range(198,Hh): P[y]=P[197]*(1-(y-197)/(Hh-197))*.0+P[2*197-y]*.55
P[:7]*=np.linspace(.1,1,7)[:,None,None]
img=np.clip(base[:,None]+P,0,255)
u=up(img,1.75); u=np.clip(u+.45*(u-blur(u,1.6)),0,255); png.write(D+'/SeaPaint.png',(u+.5).astype(np.uint8)); print('sea',u.shape)
# --- gok
g=np.median(R[70:322,310:372],1); g=blur(g[:,None,:],7,(0,)); r=np.random.default_rng(3); s=up(g,2); s=np.repeat(s[:,:1],64,1)+r.random((s.shape[0],64,1))-.5
png.write(D+'/SkyPaint.png',(np.clip(s,0,255)+.5).astype(np.uint8)); print('sky',s.shape)
# --- bulut: gok renginden sapma -> alfa
full=blur(np.median(R[:322,305:376],1)[:,None,:],6,(0,))
def matte(x0,x1,y0,y1):
    c=R[y0:y1,x0:x1]; s=full[y0:y1]; sm=c.mean(1,keepdims=True)*0+s
    # bulut kirmizi kanalda hep gokten parlaktir
    d=(c[...,0]-sm[...,0]); a=smooth(9,62,d); 
    col=(c-sm*(1-a[...,None]))/np.maximum(a[...,None],.25); col=np.where(a[...,None]>.03,col,235); k=smooth(.15,.65,a)[...,None]; col=np.array([222,236,246.])*(1-k)+col*k; return np.clip(col,0,255),a
def join(L,Rr,ov,dyr):
    (c1,a1),(c2,a2)=L,Rr; h=max(a1.shape[0],a2.shape[0]+dyr); w=a1.shape[1]+a2.shape[1]-ov; C=np.zeros((h,w,3))+235; A=np.zeros((h,w)); off=h-a1.shape[0]
    f1=np.ones(w)*0; f1[:a1.shape[1]]=1; X=np.arange(w); m=smooth(a1.shape[1]-ov,a1.shape[1],X)
    A1=np.zeros((h,w));C1=np.zeros((h,w,3))+235;A1[off:,:a1.shape[1]]=a1;C1[off:,:a1.shape[1]]=c1
    A2=np.zeros((h,w));C2=np.zeros((h,w,3))+235;o2=h-a2.shape[0]-dyr if dyr>=0 else 0;A2[o2:o2+a2.shape[0],w-a2.shape[1]:]=a2;C2[o2:o2+a2.shape[0],w-a2.shape[1]:]=c2
    w1=A1*(1-m);w2=A2*m;A=w1+w2;C=(C1*w1[...,None]+C2*w2[...,None])/np.maximum(A,1e-3)[...,None]; C[A<.01]=235; return C,A
def biggest(A):
    m=A>.08; lab=np.zeros(A.shape,int); best=(0,0); n=0
    for y,x in np.argwhere(m):
        if lab[y,x]: continue
        n+=1; st=[(y,x)]; lab[y,x]=n; c=0
        while st:
            a,b=st.pop(); c+=1
            for p,q in((a+1,b),(a-1,b),(a,b+1),(a,b-1)):
                if 0<=p<A.shape[0] and 0<=q<A.shape[1] and m[p,q] and not lab[p,q]: lab[p,q]=n; st.append((p,q))
        best=max(best,(c,n))
    k=blur((lab==best[1]).astype(float),1.0); return A*np.clip(k*2,0,1)
def save(n,C,A,f=2):
    A=biggest(A)
    e=6; A=np.pad(A,e);C=np.pad(C,((e,e),(e,e),(0,0)),mode='edge'); pm=np.dstack([C*A[...,None],A*255]); pm=up(pm,f); a=np.clip(pm[...,3:],0,255); c=np.clip(pm[...,:3]/np.maximum(a/255,.02),0,255); c=np.where(a>4,c,238); png.write(f'{D}/{n}.png',(np.dstack([c,a])+.5).astype(np.uint8)); print(n,c.shape)
def hole(M,boxes,x0,y0):
    C,A=M
    for a,b,c,d in boxes: A[c-y0:d-y0,a-x0:b-x0]=0
    return C,A
def disc(M,x0,y0,cut,cs,side=1):
    c,a=M; h,w=a.shape; Y,X=np.mgrid[0:h,0:w]; X=X+x0;Y=Y+y0; m=np.zeros((h,w))
    for cx,cy,r in cs: m=np.maximum(m,smooth(-1.2,1.2,r-np.hypot(X-cx,Y-cy)))
    k=(X-cut)*side>0; a[k]*=m[k]; return c,a
def stack(back,front,bx,dyr):
    (c1,a1),(c2,a2)=front,back; w=max(a1.shape[1],bx+a2.shape[1]); h=max(a1.shape[0],a2.shape[0]+max(0,dyr))+8; F=np.zeros((h,w,4));G=np.zeros((h,w,4)); F[...,:3]=G[...,:3]=235
    y=h-8-a1.shape[0]; F[y:y+a1.shape[0],:a1.shape[1]]=np.dstack([c1,a1]); y=h-8-a2.shape[0]-dyr; G[y:y+a2.shape[0],bx:bx+a2.shape[1]]=np.dstack([c2,a2])
    A=F[...,3]+G[...,3]*(1-F[...,3]); C=(F[...,:3]*F[...,3:]+G[...,:3]*(G[...,3]*(1-F[...,3]))[...,None])/np.maximum(A,1e-3)[...,None]; C[A<.01]=235; return C,A
A1=hole(matte(20,304,0,128),[(180,304,0,57)],20,0); A1=disc(A1,20,0,136,[(122,52,34),(108,60,33),(128,100,28),(112,98,29),(116,120,20),(84,54,38),(62,84,27),(88,98,30),(100,30,24)],-1)
c,a=A1; A1=(255-(255-c)*np.array([.62,.72,.8]),smooth(.22,.85,a))
T=disc(hole(matte(376,566,196,281),[(430,566,196,213)],376,196),376,196,524,[(530,250,30),(540,262,22)])
def rstack(fr,bk,shift,dyr):
    (c1,a1),(c2,a2)=fr,bk; pad=shift; c1=np.pad(c1,((0,0),(pad,0),(0,0)),mode='edge'); a1=np.pad(a1,((0,0),(pad,0))); return stack(bk,(c1,a1),0,dyr)
save('CloudA',*rstack(A1,T,112,2))
D2=disc(hole(matte(376,566,196,281),[(430,566,196,213)],376,196),376,196,524,[(530,250,30),(540,262,22)])
B2=hole(matte(120,300,196,297),[(205,300,196,240)],120,196); B2=disc(B2,120,196,138,[(140,264,31)],-1)
save('CloudB',*stack(B2,D2,108,-4))
save('CloudC',*matte(436,570,146,190))

# gemiler: ufuk pusu, su cizgisi ve kopuk; marti sayfasi
def half(I):
    pm=np.dstack([I[...,:3]*I[...,3:]/255,I[...,3]]); pm=(pm[0::2,0::2]+pm[1::2,0::2]+pm[0::2,1::2]+pm[1::2,1::2])/4; return np.dstack([pm[...,:3]*255/np.maximum(pm[...,3:],1),pm[...,3]])
for n,src,hz,cut in(('ShipA','ShipA',.26,424),('ShipB','ShipB',.44,424),('ShipC','ShipA',.60,424)):
    I=png.read(f'{D}/s/{src}.png').astype(np.float64)[:cut]; H,Wd=I.shape[:2]; yy=np.linspace(0,1,H)[:,None]; h=hz*(.85+.3*yy); I[...,:3]=I[...,:3]*(1-h[...,None])+np.array([150,208,236.])*h[...,None]
    X=np.arange(Wd); bot=I[-3,:,3]>128; x0,x1=X[bot].min(),X[bot].max(); rng=np.random.default_rng(4); wob=blur(rng.random((1,Wd)),7,(1,))[0]; wob=(wob-wob.min())/np.ptp(wob)
    for y in range(H-13,H):
        f=((X>x0-16)&(X<x1+16)).astype(float)*smooth(x0-16,x0+10,X)*smooth(-x1-16,-x1+10,-X)*smooth(H-13+9*wob-2,H-13+9*wob+2,y)*.85*(1-smooth(H-4,H,y)*.7); a=I[y,:,3]/255; na=f+a*(1-f); I[y,:,:3]=(np.array([232,248,252.])*f[:,None]+I[y,:,:3]*(a*(1-f))[:,None])/np.maximum(na,1e-3)[:,None]; I[y,:,3]=na*255
    I=half(I); png.write(f'{D}/{n}.png',(np.clip(I,0,255)+.5).astype(np.uint8)); print(n,I.shape)
f=[png.read(f'{D}/b/b{i:02d}.png') for i in range(48)]; png.write(D+'/Gull.png',np.vstack([np.hstack(f[r*8:r*8+8]) for r in range(6)]))
