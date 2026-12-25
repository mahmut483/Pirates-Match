import numpy as np, zlib, struct, sys
OUT=sys.argv[1]
def png(n,im):
    im=(np.clip(im,0,1)*255+.5).astype(np.uint8); raw=b''.join(b'\0'+r.tobytes() for r in im); ck=lambda t,b: struct.pack('>I',len(b))+t+b+struct.pack('>I',zlib.crc32(t+b))
    ct={3:2,4:6}[im.shape[2]]; open(OUT+'/'+n,'wb').write(b'\x89PNG\r\n\x1a\n'+ck(b'IHDR',struct.pack('>IIBBBBB',im.shape[1],im.shape[0],8,ct,0,0,0))+ck(b'IDAT',zlib.compress(raw,9))+ck(b'IEND',b''))
def grid(n): y,x=np.mgrid[0:n,0:n]; return (x+.5)/n*2-1,-((y+.5)/n*2-1)
ss=lambda a,b,t:(lambda q:q*q*(3-2*q))(np.clip((t-a)/(b-a),0,1))
def A(a,c=None): a=np.clip(a,0,1); rgb=np.ones(a.shape+(3,)) if c is None else c; return np.concatenate([rgb,a[...,None]],-1)
edge=lambda x,y: ss(1.,.86,np.sqrt(x*x+y*y))
# plump four-point star with a soft glow (body in red channel = hot core)
x,y=grid(128); a=(np.abs(x)**.62+np.abs(y)**.62)**(1/.62); body=ss(.80,.70,a); core=ss(.62,.30,a); r=np.sqrt(x*x+y*y); g=np.exp(-(r/.34)**2)*.38
png('Star.png',A(np.maximum(body,g)*edge(x,y),np.stack([core]*3,-1)))
# thin twinkle: long cross, short diagonals, small round core
def ray(x,y,l,w): return np.clip(1-np.abs(x)/l,0,1)**1.6*np.exp(-(y/(w*np.clip(1-np.abs(x)/l,.02,1)))**2)
d=.7071; t=np.maximum(ray(x,y,.96,.085),ray(y,x,.96,.085)); t=np.maximum(t,.6*np.maximum(ray((x+y)*d,(x-y)*d,.40,.06),ray((x-y)*d,(x+y)*d,.40,.06))); t=np.maximum(t,np.exp(-(r/.15)**2)); 
png('Twinkle.png',A(np.maximum(t,.30*np.exp(-(r/.30)**2))*edge(x,y),np.stack([ss(.25,.8,t)]*3,-1)))
png('Glow.png',A((np.exp(-(r/.42)**2)-np.exp(-(1/.42)**2))*edge(x,y),np.stack([ss(.9,.2,r)]*3,-1)))
# soap bubble: thin bright rim, faint inner film, two glints
x,y=grid(192); r=np.sqrt(x*x+y*y); an=np.arctan2(y,x); rim=np.exp(-((r-.80)/.035)**2)*.95+np.exp(-((r-.72)/.09)**2)*.40*(r<.8)+np.exp(-((r-.80)/.07)**2)*.25
film=.10*ss(.80,.74,r)+.16*ss(.25,.78,r)*(r<.8); gl=lambda a0,w,rr,h: np.exp(-((np.angle(np.exp(1j*(an-a0))))/w)**2-((r-rr)/h)**2)
png('Bubble.png',A((rim+film+.9*gl(2.3,.32,.60,.06)+.5*gl(-.8,.22,.62,.045))*edge(x,y)))
x,y=grid(192); r=np.sqrt(x*x+y*y); png('Ring.png',A((np.exp(-((r-.80)/.05)**2)*.7+np.exp(-((r-.74)/.12)**2)*.3)*edge(x,y)))
# streak: pointed at the tail (left), round at the head (right)
yy,xx=np.mgrid[0:32,0:128]; u=(xx+.5)/128; v=(yy+.5)/32*2-1; w=.75*u**.8*ss(1.,.94,u)+.02; png('Streak.png',A(np.exp(-(v/w*1.5)**2)*u**1.3*ss(1.,.95,u)*ss(1,.7,np.abs(v))))
# tiling noise: 4 different value-noise fields
rng=np.random.default_rng(7); n=128
def vn(f,seed):
    g=np.random.default_rng(seed).random((f,f)); y,x=np.mgrid[0:n,0:n]; x=x/n*f; y=y/n*f; i=x.astype(int);j=y.astype(int); s=x-i;t=y-j; s=s*s*(3-2*s);t=t*t*(3-2*t); i1=(i+1)%f;j1=(j+1)%f
    return (g[j,i]*(1-s)+g[j,i1]*s)*(1-t)+(g[j1,i]*(1-s)+g[j1,i1]*s)*t
fb=lambda s,f: (vn(f,s)*.55+vn(f*2,s+1)*.28+vn(f*4,s+2)*.17); nz=lambda a:(a-a.min())/(a.max()-a.min()); N4=np.stack([nz(fb(1,4)),nz(fb(11,8)),nz(vn(16,21)),nz(vn(32,31))],-1); png('Noise.png',N4)
# smoke puffs 2x2
P=np.zeros((256,256,4)); 
for k in range(4):
    x,y=grid(128); r=np.sqrt(x*x+y*y); q=nz(fb(40+k*5,4)); b=np.zeros_like(x); R=np.random.default_rng(60+k)
    for _ in range(9): a,l=R.random()*6.28,R.random()*.42; s=.26+R.random()*.16; b=np.maximum(b,ss(s+.10,s-.10,np.hypot(x-l*np.cos(a),y-l*np.sin(a))+(q-.5)*.22))
    P[(k//2)*128:(k//2+1)*128,(k%2)*128:(k%2+1)*128]=A(b*ss(.98,.6,r)*(.55+.45*q),np.stack([.80+.20*ss(-.6,.6,y+(q-.5))]*3,-1))
png('Smoke.png',P)
# shadows: big soft one (super bomb), then crisp model-shaped ones
x,y=grid(128); r=np.sqrt(x*x+y*y); black=lambda a:A(a,np.zeros(a.shape+(3,)))
png('SoftShadow.png',black(ss(1.,.66,r))); png('BombShadow.png',black(ss(.98,.84,r)))
# rocket silhouette, 72 px per model unit
h,w=136,192; yy,xx=np.mgrid[0:h*4,0:w*4]; X=np.abs((xx+.5)/4-w/2)/72; Y=np.abs((yy+.5)/4-h/2)/72
R=np.where(X<.42,.672,0); R=np.maximum(R,.86*np.sqrt(np.clip(1-((X-.45)/.135)**4,0,1))); t=np.clip((X-.52)/.66,0,1); R=np.maximum(R,np.where((X>=.52)&(X<1.18),.765*(1-t**1.75)**.78,0)); R=np.maximum(R,.235*np.sqrt(np.clip(1-(np.clip(X-1.05,0,9)/.2)**2,0,1))*(X>.9))
m=(Y<R)*1.; q=np.arange(-28,29); g=np.exp(-(q/11.)**2); g/=g.sum()
for ax in (0,1): m=np.apply_along_axis(lambda v:np.convolve(v,g,'same'),ax,m)
png('RocketShadow.png',black(m.reshape(h,4,w,4).mean((1,3))))
# spark drop: solid bead with a tapering tail (head on the right)
yy,xx=np.mgrid[0:64,0:128]; u=(xx+.5)/64-1; v=(yy+.5)/32-1; wd=np.where(u>.45,np.sqrt(np.clip(.42**2-(u-.45)**2,0,1)),.42*np.clip((u+.92)/1.37,0,1)**.8)/.5
png('Drop.png',A(ss(.0,.16,wd*1.-np.abs(v))*(wd>0),np.stack([ss(.1,.55,wd-np.abs(v))]*3,-1)))

# FireNoise: doseyen kabarcikli gurultu (R iri puflar, G ince puflar, B isin seritleri, A yumusak bulut)
def gn(f,seed,n=256):
    R=np.random.default_rng(seed); a=R.random((f,f))*2*np.pi; gx,gy=np.cos(a),np.sin(a); y,x=np.mgrid[0:n,0:n]/n*f; i=x.astype(int); j=y.astype(int); u=x-i; v=y-j; i0,j0,i1,j1=i%f,j%f,(i+1)%f,(j+1)%f; w=lambda t:t*t*t*(t*(t*6-15)+10)
    d=lambda ii,jj,dx,dy: gx[jj,ii]*dx+gy[jj,ii]*dy; s,t=w(u),w(v)
    return (d(i0,j0,u,v)*(1-s)+d(i1,j0,u-1,v)*s)*(1-t)+(d(i0,j1,u,v-1)*(1-s)+d(i1,j1,u-1,v-1)*s)*t
def eq(a): r=a.ravel().argsort().argsort().reshape(a.shape)/(a.size-1); return .6*r+.4*nz(a)
bil=lambda s,f:1-(np.abs(gn(f,s))*1.0+np.abs(gn(f*2,s+1))*.5+np.abs(gn(f*4,s+2))*.25)
st=np.random.default_rng(90); row=nz(sum(np.interp(np.arange(256)/256*f,np.arange(f+1),(lambda q:np.append(q,q[0]))(st.random(f)))*w for f,w in ((16,.5),(32,.35),(64,.25))))
png('FireNoise.png',np.stack([eq(bil(70,6)),eq(bil(80,12)),np.repeat(row[None],256,0),eq(gn(3,95)+.5*gn(6,96)+.25*gn(12,97))],-1))

# propeller: blade layout copied from models.py (blade_at)
def blade_xy(a,b,th0): s=(a+1)/2; r=.20+s*1.05; th=th0-.62*s**1.35; side=b*.66*(.84+.24*a-.18*a*a); return r*np.cos(th)-side*np.sin(th),r*np.sin(th)+side*np.cos(th)
def blur(m,s):
    q=np.arange(-int(3*s),int(3*s)+1); g=np.exp(-(q/s)**2/2); g/=g.sum()
    for ax in (0,1): m=np.apply_along_axis(lambda v:np.convolve(v,g,'same'),ax,m)
    return m
n=192; hi=n*2; m=np.zeros((hi,hi)); ppu=hi/2.8                        # 2.8 model units across
f,w=np.meshgrid(np.linspace(0,1,500),np.linspace(0,2*np.pi,1600)); a,b=f*np.cos(w),f*np.sin(w)
for k in range(3): X,Y=blade_xy(a,b,np.pi/2+2*np.pi*k/3); m[np.clip((hi/2-Y*ppu).astype(int),0,hi-1),np.clip((hi/2+X*ppu).astype(int),0,hi-1)]=1
x,y=grid(hi); m=np.maximum(m,(np.hypot(x,y)*1.4<.55)*1.); png('PropellerShadow.png',black(np.clip(blur(m,6)*1.1,0,1).reshape(n,2,n,2).mean((1,3))))
# rotor blur: orange disc, brighter toward the gold rim, three soft swirls
n=256; x,y=grid(n); r=np.hypot(x,y)*1.06; an=np.arctan2(y,x); sw=.5+.5*np.cos(3*(an+1.5*r)); sw=sw**1.6
mix=lambda c0,c1,t:c0*(1-t[...,None])+c1*t[...,None]; hx=lambda h:np.array([(h>>16&255)/255,(h>>8&255)/255,(h&255)/255])
c=mix(hx(0xF2560A)[None,None],hx(0xFF9A22)[None,None],sw); c=mix(c,hx(0xFFF0C4)[None,None],.85*np.exp(-((r-.60)/.13)**2)*(.35+.65*sw)); c=mix(c,hx(0xFFD23A)[None,None],ss(.80,.92,r))
al=ss(1.,.95,r)*(.50+.34*sw+.16*ss(.80,.92,r)); png('RotorBlur.png',A(al,c))
# spiky impact star: long and short rays with a hot heart
R=np.random.default_rng(5); k=14; ang=(np.arange(k)+R.random(k)*.55)*2*np.pi/k; ln=np.where(np.arange(k)%2==0,.86+.12*R.random(k),.50+.16*R.random(k)); s=np.zeros_like(r); r=np.hypot(x,y)
for a0,l in zip(ang,ln): u=x*np.cos(a0)+y*np.sin(a0); v=np.abs(-x*np.sin(a0)+y*np.cos(a0)); wd=.135*np.clip(1-u/l,0,1)**.85; s=np.maximum(s,(u>0)*ss(.0,.022,wd-v))
s=np.maximum(s,ss(.36,.30,r)); g=np.exp(-(r/.5)**2)*.35; png('Burst.png',A(np.maximum(s,g)*edge(x,y),np.stack([ss(.62,.18,r+.10*(1-s))]*3,-1)))
# electric arcs hugging a gem, 2x2: broken, jagged rounded rings
P=np.zeros((512,512,4)); x,y=grid(256); r=np.hypot(x,y); t=(np.arctan2(y,x)/(2*np.pi))%1
def wave(seed,f): q=np.random.default_rng(seed).random(f)*2-1; return np.interp(t*f,np.arange(f+1),np.append(q,q[0]))
for k in range(4):
    a=np.zeros_like(r)
    for j in range(2):
        rr=.66+.05*j+.050*wave(200+k*9+j,9)+.040*wave(300+k*9+j,26)+.018*wave(400+k*9+j,60); on=ss(-.05,.25,wave(500+k*9+j,7)); d=np.abs(r-rr); a=np.maximum(a,on*np.maximum(ss(.018,.006,d),.45*np.exp(-(d/.045)**2)))
    P[(k//2)*256:(k//2+1)*256,(k%2)*256:(k%2+1)*256]=A(a*edge(x,y),np.stack([ss(.45,.9,a)]*3,-1))
png('Arcs.png',P)
