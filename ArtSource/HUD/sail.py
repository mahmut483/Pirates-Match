# Ust ve alt bant: yelken bezi. Dikisli kumas serit, kenarda kivrik pay ve halat; ustte kusgozleri (altta butonlarin arkasindan tasardi).
#   python3 sail.py <cikti klasoru>   -> HeaderHull, HeaderSide (yana dosenir), FooterHull (yana dosenir)
import os, sys
HERE=os.path.dirname(os.path.abspath(__file__)); sys.path[:0]=[os.path.join(HERE,'../Backdrop')]
import png, numpy as np
K=1.25; PITCH=200; DASH=400/31                                          # 1080 genislikte 1 birim = 1 px, K kat cizilir; PITCH: bez eni (400'u bolmeli)
hx=lambda h: np.array([(h>>s)&255 for s in(16,8,0)],float)/255
CLOTH,LIGHT,SHADE,FOLD=hx(0xEEE0C0),hx(0xFDF5E0),hx(0xCFB68A),hx(0xB4966A)
STITCH=hx(0x9A7748); ROPE,ROPE_HI,ROPE_LO,ROPE_LINE=hx(0xE3AC55),hx(0xFFE0A0),hx(0xA8692A),hx(0x5A2E12)
def sm(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def mix(a,b,t): return a+(b-a)*t[...,None]
def blur(a,s,ax,mode):
    r=int(3*s+1); k=np.exp(-np.arange(-r,r+1)**2/(2*s*s)); k/=k.sum(); p=[(0,0)]*a.ndim; p[ax]=(r,r); q=np.pad(a,p,mode=mode); return np.apply_along_axis(lambda v:np.convolve(v,k,'valid'),ax,q)
def folds(seed,H,sx,sy):
    """400 birimde bir tekrar eden, dusey uzayan yumusak kirisiklar (-1..1)"""
    n=np.random.default_rng(seed).normal(size=(int(H*K),int(400*K))); n=blur(blur(n,sx*K,1,'wrap'),sy*K,0,'reflect'); return n/np.abs(n).max()
def cloth(X,Y,H,edge,seeds):
    """X,Y: birim; edge: halata uzaklik (iceride +)"""
    ix=np.floor(X*K).astype(int)%int(400*K); iy=np.clip((Y-Y.min())*K,0,int(H*K)-1).astype(int)
    a=folds(seeds[0],H,26,120)[iy,ix]; b=folds(seeds[1],H,11,60)[iy,ix]; w=folds(seeds[2],H,.8,.8)[iy,ix]
    u=(X+PITCH/2)%PITCH/PITCH; c=np.abs(u-.5)*2                          # 0 serit ortasi, 1 dikis
    col=np.broadcast_to(CLOTH,X.shape+(3,)).copy()
    col=mix(col,LIGHT,.75*sm(.75,0,c)*(0.75+.25*a)); col=mix(col,SHADE,.42*sm(.55,1,c))      # her serit hafifce sisik
    col=mix(col,SHADE,.28*sm(.10,.40,a)); col=mix(col,LIGHT,.40*sm(.12,.40,-a)); col=mix(col,FOLD,.16*sm(.18,.42,b)); col*=(1+.022*w)[...,None]
    # serit eki: ust uste binen pay, iki sira dikis
    d=X%PITCH-PITCH/2
    lap=sm(-9.6,-8.4,d)*sm(9.6,8.4,d); col=mix(col,LIGHT,.45*lap); col=mix(col,FOLD,.75*np.exp(-((d-9.6)/1.1)**2)); col=mix(col,FOLD,.38*sm(9,10,d)*sm(20,10,d)); col=mix(col,FOLD,.35*np.exp(-((d+9.6)/.9)**2))
    dash=sm(.10,.20,(Y/13)%1)*sm(.72,.62,(Y/13)%1)
    for q in(-5,5): col=mix(col,STITCH,.72*dash*sm(1.5,.7,np.abs(d-q)))
    return col
def hem(col,edge,along):
    """kenar boyunca kivrik pay, dikis ve kusgozleri"""
    col=mix(col,LIGHT,.38*sm(31,29.6,edge)); col=mix(col,FOLD,.70*np.exp(-((edge-31)/1.2)**2)); col=mix(col,FOLD,.30*sm(41,31,edge)*sm(30.5,31.5,edge))
    dash=sm(.10,.20,(along/DASH)%1)*sm(.72,.62,(along/DASH)%1); col=mix(col,STITCH,.72*dash*sm(1.5,.7,np.abs(edge-26.5)))
    col=mix(col,FOLD,.55*sm(19,9,edge)); return col                           # halatin beze dusen golgesi
def eyelets(col,X,Y,pts):
    for x,y in pts:
        r=np.hypot(X-x,Y-y-1.5); col=mix(col,FOLD,.55*sm(11.5,7,r)); r=np.hypot(X-x,Y-y); ring=mix(np.broadcast_to(hx(0xF2B63C),col.shape),hx(0xFFE9A6),sm(1,-6,Y-y)); ring=mix(ring,hx(0x9C5A18),sm(1,7,Y-y))
        col=mix(col,hx(0x6B3A12),sm(9.1,8.1,r)); col=col+(ring-col)*sm(8.0,7.0,r)[...,None]; col=mix(col,hx(0x4A2A12),sm(4.4,3.4,r))
    return col
def rope(dist,along,R=11.5,twist=23):
    """dist: eksene uzaklik (isaretli, + iceri/yukari), donus renk ve ortu"""
    v=np.clip(dist/R,-1,1); s=(along/twist+v*.42)%1; k=np.abs(s-.5)*2                      # 1: iki kivrim arasi
    col=np.broadcast_to(ROPE,dist.shape+(3,)).copy(); col=mix(col,ROPE_HI,.85*sm(.55,.0,np.hypot((v-.38)/.55,k*.9))); col=mix(col,ROPE_LO,.80*sm(-.05,-.95,v)); col=mix(col,ROPE_LO,.65*sm(.55,.95,k)); col=mix(col,ROPE_LINE,.85*sm(.84,.97,k))
    a=np.abs(dist); puff=R-1.6*sm(.7,1,k); col=mix(col,ROPE_LINE,sm(puff-2.6,puff-1.4,a)); return col,sm(puff+.55/K,puff-.55/K,a)
def field(X,Y,P):
    """cizgiye isaretli uzaklik (ustu +) ve cizgi boyunca yol"""
    P=np.asarray(P,float); L=np.r_[0,np.cumsum(np.hypot(*np.diff(P,axis=0).T))]; best=np.full(X.shape,1e9); al=np.zeros(X.shape); sg=np.zeros(X.shape)
    for i in range(len(P)-1):
        a,b=P[i],P[i+1]; e=b-a; l=np.hypot(*e)
        if l<1e-9: continue
        t=np.clip(((X-a[0])*e[0]+(Y-a[1])*e[1])/l**2,0,1); dx=X-a[0]-t*e[0]; dy=Y-a[1]-t*e[1]; d=np.hypot(dx,dy); m=d<best; best=np.where(m,d,best); al=np.where(m,L[i]+t*l,al); sg=np.where(m,np.sign(e[1]*dx-e[0]*dy),sg)
    return best*sg,al,L
def out(name,col,alpha,dy,s,op,dark=hx(0x2A0E04)):
    q=np.zeros_like(alpha); n=int(round(abs(dy)*K))
    if dy>0: q[n:]=alpha[:-n]
    else: q[:-n]=alpha[n:]
    sh=np.clip(blur(blur(q,s*K,1,'edge'),s*K,0,'constant')*op,0,1); A=alpha+sh*(1-alpha); rgb=(col*alpha[...,None]+dark*(sh*(1-alpha))[...,None])/np.maximum(A,1e-5)[...,None]
    png.write(f'{sys.argv[1]}/{name}.png',(np.clip(np.dstack([rgb,A]),0,1)*255+.5).astype(np.uint8))
def grid(x0,x1,y0,y1): return np.meshgrid(x0+(np.arange(int(round((x1-x0)*K)))+.5)/K,y0+(np.arange(int(round((y1-y0)*K)))+.5)/K)
def lower():
    """bandin alt cizgisi: duz, ortada lombozun altindan dolanir (lomboz merkezi y=300)"""
    cy,R,e,k=300,214,450,42; dx=np.sqrt(R*R-(e-cy)**2); a=np.arctan2(e-cy,dx); t=np.linspace(np.pi-a,a,90); arc=np.c_[R*np.cos(t),cy+R*np.sin(t)]
    j=np.argmin(np.abs(np.hypot(arc[:40,0]+dx,arc[:40,1]-e)-k)); T=np.linspace(0,1,24)[:,None]; bz=lambda p,c,q:np.array(p)*(1-T)**2+np.array(c)*2*T*(1-T)+np.array(q)*T*T
    return np.r_[[(-1200,e)],bz((-dx-k*1.25,e),(-dx,e),arc[j]),arc[j+1:-j-1],bz(arc[-1-j],(dx,e),(dx+k*1.25,e)),[(1200,e)]]
def header():
    seeds=(3,8,21); tw=400/17; P=lower(); X,Y=grid(-590,590,-55,565); d,al,L=field(X,Y,P); al=al-L[-1]/2
    # duz kisimda yol = x: yan kareyle bulusur ve 400'de bir tekrar eder; aradaki fark kivrima yayilir
    B=330; end=field(np.array([[B+.0]]),np.array([[450.]]),P)[1][0,0]-L[-1]/2; al=np.where(np.abs(X)>B,X,al*B/end)
    col=hem(cloth(X,Y,620,d,seeds),d,al); col=eyelets(col,X,Y,[(s*x,421.5) for s in(-1,1) for x in(300,500)]); col=col*(1-.10*sm(120,-20,Y))[...,None]
    r,ra=rope(d,al,twist=tw); finish('HeaderHull',col,d,r,ra,12,9,.50)
    X,Y=grid(590,990,-55,565); d=450-Y; col=hem(cloth(X,Y,620,d,seeds),d,X); col=eyelets(col,X,Y,[(x,421.5) for x in(700,900)]); col=col*(1-.10*sm(120,-20,Y))[...,None]
    r,ra=rope(d,X,twist=tw); finish('HeaderSide',col,d,r,ra,12,9,.50)
def finish(name,col,d,r,ra,*shadow):
    out(name,col*(1-ra[...,None])+r*ra[...,None],np.maximum(sm(-.5/K,.5/K,d),ra),*shadow)
def footer():
    W=688; X,Y=grid(0,W,-30,400); d=Y-45; s=W/800; seeds=(5,13,34)                       # 800 birimlik bez 688'e sigdirilir: desen dikissiz doner
    col=hem(cloth(X/s,Y,430,d,seeds),d,X); col=col*(1-.14*sm(120,400,Y))[...,None]
    r,ra=rope(-d,X,twist=W/29); finish('FooterHull',col,d,r,ra,-8,8,.42)
if __name__=='__main__': header(); footer()
