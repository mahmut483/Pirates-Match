# Oyun ekrani HUD parcalari (Unity sprite'lari). blender -b -P parts.py -- <ornek> parca[:olcek] ...
# Bicim ve malzemeler kit.py'de; burada parcalara ayirma, golge ve disa aktarma var. 1 birim = 100 px (1080 genislik).
import os, sys, numpy as np
HERE=os.path.dirname(os.path.abspath(__file__)); src=open(os.path.join(HERE,'kit.py')).read(); exec(src[:src.index('import time\nfor a in A[1:]')])
RAW,DST=os.path.join(HERE,'u/raw/'),os.path.join(HERE,'u/out/')
# ---------------------------------------------------------------- golge / kontur (numpy)
def load(p): im=bpy.data.images.load(p); w,h=im.size; a=np.array(im.pixels[:],np.float32).reshape(h,w,4)[::-1].copy(); bpy.data.images.remove(im); return a
def save(a,p):
    h,w=a.shape[:2]; im=bpy.data.images.new('o',w,h,alpha=True); im.pixels[:]=np.clip(a[::-1],0,1).ravel().tolist(); im.filepath_raw=p; im.file_format='PNG'; im.save(); bpy.data.images.remove(im)
def blur(m,s,edge=False):
    if s<=0: return m
    r=int(3*s+1); k=np.exp(-np.arange(-r,r+1)**2/(2*s*s)); k/=k.sum()
    def ax(m,i): p=[(0,0),(0,0)]; p[i]=(r,r); q=np.pad(m,p,mode='edge' if edge and i==1 else 'constant'); return np.apply_along_axis(lambda v:np.convolve(v,k,'valid'),i,q)
    return ax(ax(m,0),1)
def under(a,m,col,al):
    """m maskesini a'nin altina koy"""
    c=np.array([((col>>q)&255)/255 for q in (16,8,0)],np.float32); s=np.clip(m*al,0,1); A_=a[...,3]; o=A_+s*(1-A_); out=np.zeros_like(a); out[...,3]=o; out[...,:3]=(a[...,:3]*A_[...,None]+c*(s*(1-A_))[...,None])/np.maximum(o,1e-5)[...,None]; return out
def shadow(a,dy,s,col,al,edge=False):
    dy=int(round(dy)); m=a[...,3]; q=np.zeros_like(m)
    if dy>0: q[dy:]=m[:-dy]
    elif dy<0: q[:dy]=m[-dy:]
    else: q=m
    return under(a,blur(q,s,edge),col,al)
def outline(a,r,col,al): return under(a,np.clip(blur(a[...,3],r)*2.4,0,1),col,al)
def straight(a):
    """saydam yerlerde renk komsudan tassin (kenarda koyu sacak olmasin)"""
    return a
# ---------------------------------------------------------------- esit isik (uzayan parcalarda dikis olmasin)
def sunrig():
    rig(0,0,1,1); [bpy.data.objects.remove(o) for o in list(S.objects) if o.type=='LIGHT']
    for rot,e,col in (((-52,-8,0),1.05,(1,.97,.92)),((0,0,0),.55,(1,1,1))):
        d=bpy.data.lights.new('s','SUN'); d.energy=e; d.angle=.5; d.color=col; o=bpy.data.objects.new('s',d); S.collection.objects.link(o); o.rotation_euler=[math.radians(q) for q in rot]
def hull(joints):
    gold=GOLD(); navy=mat('navy',*NAVY,rough=.6,spec=.12,hi=0x74B2FF,lo=0x0E2F68,y=(-5.1,-.2)); navyD=mat('navyD',0x12397A,rough=.8,spec=0); navyL=mat('navyL',0x5C9FF0,rough=.8,spec=0)
    cy,R_,edge=-3.0,2.14,-4.5; dx=math.sqrt(R_*R_-(edge-cy)**2); a=math.degrees(math.atan2(edge-cy,dx)); ar=arc(0,cy,R_,180-a,360+a,60); L=(-dx,edge); k=.42
    p0=Vector((-dx-k*1.25,edge)); p1=Vector((dx+k*1.25,edge)); j0=min(range(30),key=lambda i:abs((Vector(ar[i])-Vector(L)).length-k)); j1=len(ar)-1-j0
    bz=lambda p,c,q:[tuple(p*(1-t)**2+Vector(c)*2*t*(1-t)+q*t*t) for t in [i/12 for i in range(13)]]
    low=[(-9,edge)]+bz(p0,L,Vector(ar[j0]))+ar[j0+1:j1]+bz(Vector(ar[j1]),(dx,edge),p1)+[(9,edge)] if joints else [(-9,edge),(9,edge)]
    plate('hull',[(-9,1.5)]+low+[(9,1.5)],navy,-.5,0,.05); [groove((-9,9),y,0,navyD,navyL) for y in (-.95,-3.95)]
    for x,y0,y1 in ((-2.62,-.95,1.5),(3.05,-.95,1.5),(-1.98,-3.95,-.95),(1.98,-3.95,-.95)) if joints else ():
        plate('j',rrect(x,(y0+y1)/2,.03,y1-y0-.03,.014,3),navyD,-.02,.004,.002)
        if y1>0: [ball(x+d,q,0,.034,navyD,.6) for d in (-.14,.14) for q in (-.22,-.76)]
    tube('rail',low,gold,.105,0,False)
def HeaderHull(): hull(True); sunrig(); cam(0,-3,6.8,6.0)
def HeaderSide(): hull(False); sunrig(); cam(4,-3,.24,6.0)
def FooterHull():
    gold=GOLD(); navy=mat('navy',*NAVY,rough=.6,spec=.12,hi=0x74B2FF,lo=0x0E2F68,y=(-3.4,-.2)); navyD=mat('navyD',0x12397A,rough=.8,spec=0); navyL=mat('navyL',0x5C9FF0,rough=.8,spec=0); e=-.45
    plate('hull',[(-6,e),(6,e),(6,-5),(-6,-5)],navy,-.5,0,.05); tube('rail',[(-6,e),(6,e)],gold,.105,0,False); groove((-6,6),-2.72,0,navyD,navyL); sunrig(); cam(0,-1.55,.24,3.7)
def Porthole():
    cy=0; navyD=mat('navyD',0x12397A,rough=.8,spec=0); ring=GOLD(); C=lambda r:arc(0,0,r,0,360,96)[:-1]
    plate('ringBack',C(1.93),navyD,-.1,.05,.03,[C(1.6)]); plate('ring',C(1.86),ring,0,.30,.14,[C(1.50)],8); plate('ringLine',C(1.56),LINE(0x0B3E66),-.1,.03,.005,[C(1.455)])
    sea=mat('sea',0x7BEBEA,0x1187AE,rough=.9,y=(-1.5,1.2),spec=0); plate('glass',C(1.56),sea,-.1,.02,.01); rig(0,.4,10.8,5.6); cam(0,0,4.2,4.2)
def Card():
    gold=GOLD(); navyD=mat('navyD',0x12397A,rough=.8,spec=0); cream=mat('cream',*CREAM,rough=.9,y=(-4.15,-1.7),spec=0,glow=.5); wood=mat('wood',*WOOD,rough=.5,spec=.2,hi=0xE8955A,lo=0x481606,y=(-1.85,-1.2)); brown=LINE(0x8A4A14)
    x=0; w=2.86; y0,y1=-4.14,-1.55; c=(y0+y1)/2; h=y1-y0
    plate('cardOut',rrect(x,c,w+.09,h+.09,.40),navyD,-.05,.06,.02); plate('cardRim',rrect(x,c,w,h,.36),gold,-.05,.17,.08,[rrect(x,c,w-.25,h-.25,.24)]); plate('cardLine',rrect(x,c,w-.2,h-.2,.26),brown,-.06,.075,.005); plate('card',rrect(x,c,w-.32,h-.32,.21),cream,-.06,.085,.008)
    def board(g):
        W2,h=1.55+g,.31+g; up=lambda u:.10*(1-(u/1.55)**2); n=24; r=.13+g*.6; Y=-1.52
        top=[(u,Y+h+up(u)) for u in [W2-r-(2*(W2-r))*i/n for i in range(n+1)]]; bot=[(u,Y-h+up(u)) for u in [-(W2-r)+(2*(W2-r))*i/n for i in range(n+1)]]; e=up(W2-r)
        return arc(W2-r,Y+h-r+e,r,0,90,8)+top[1:-1]+arc(-W2+r,Y+h-r+e,r,90,180,8)+arc(-W2+r,Y-h+r+e,r,180,270,8)+bot[1:-1]+arc(W2-r,Y-h+r+e,r,270,360,8)
    plate('boardRim',board(.06),gold,.1,.34,.08); plate('boardLine',board(-.005),brown,.2,.345,.01); plate('board',board(-.045),wood,.2,.41,.05); [ball(q*1.33,-1.49,.40,.052,gold,.8) for q in (-1,1)]
    rig(-1.5,-2.6,10.8,5.6); cam(0,-2.75,3.7,3.7)
def Tray():
    gold=GOLD(); navyD=mat('navyD',0x12397A,rough=.8,spec=0); tray=mat('tray',0x5CE2E4,0x1FA8C9,rough=.45,coat=.2,y=(-.93,.82),spec=.2,hi=0xC4FBF4,lo=0x0C6A96); tl=LINE(0x0A3F6B); c=(0,0)
    plate('o',squircle(*c,2.24,2.18),navyD,-.05,.04,.02); plate('rim',squircle(*c,2.14,2.08),gold,-.05,.24,.10,[squircle(*c,1.84,1.78)],8); plate('l',squircle(*c,1.92,1.86),tl,-.06,.05,.01); plate('back',squircle(*c,1.80,1.74),tray,-.40,.26,.20,(),10); rig(0,-.08,10.8,3.4); cam(0,0,2.4,2.4)
def Gear():
    gold=GOLD(); navyD=mat('navyD',0x12397A,rough=.8,spec=0); c=(0,0); face=mat('face',0x4A97F2,0x2460BE,rough=.4,coat=.2,hi=0xA9D4FF,lo=0x123F86,y=(-.62,.58)); crm=mat('crm',0xFFF3D6,0xF3DCA8,rough=.4,y=(-.42,.38))
    plate('so',arc(*c,.82,0,360,72)[:-1],navyD,-.05,.04,.02); plate('sR',arc(*c,.76,0,360,72)[:-1],gold,-.05,.2,.09); plate('sF',arc(*c,.62,0,360,72)[:-1],face,.1,.32,.10); gear=[]
    for i in range(8): b=45*i; gear+=[(r*math.cos(math.radians(b+d)),r*math.sin(math.radians(b+d))) for r,d in ((.285,-15),(.40,-9.5),(.40,9.5),(.285,15))]
    plate('gear',gear,crm,.3,.46,.045,[arc(*c,.135,0,360,40)[:-1]]); rig(0,-.02,10.8,3.4); cam(0,0,1.8,1.8)
SH=(0x05143C,.55)
def post(n,s):
    a=load(RAW+n+'.png'); u=s*100/100
    if n in ('HeaderHull','HeaderSide'): a=shadow(a,12*u,9*u,0x140802,.55,True)
    elif n=='FooterHull': a=shadow(a,-8*u,8*u,0x140802,.45,True)
    elif n in ('Porthole','Card'): a=shadow(a,5*u,7*u,*SH)
    elif n in ('Tray','Gear'): a=shadow(a,3*u,4*u,0x05143C,.40)
    elif n in ('hammer','cannon','bomb'): q=s*1.27; a=shadow(outline(a,1.6*q,0x280E1E,.85),8*q,5*q,0x043250,.5)
    elif n=='badge': q=s*1.08; a=shadow(a,4*q,2*q,0x041E3C,.45)
    save(a,DST+n[0].upper()+n[1:]+'.png')
def bar(s=1.25):
    def cap(w,h,r):
        y,x=np.mgrid[0:h,0:w]+.5; dx=np.abs(x-w/2)-(w/2-r-1); dy=np.abs(y-h/2)-(h/2-r-1); d=np.hypot(np.maximum(dx,0),np.maximum(dy,0))+np.minimum(np.maximum(dx,dy),0)-r; return np.clip(.5-d,0,1),y/h
    C=lambda h_:np.array([((h_>>q)&255)/255 for q in (16,8,0)],np.float32)
    h=36; w=80; m,v=cap(w,h,h/2-1); a=np.zeros((h,w,4),np.float32); t=np.clip((v-.12)*7,0,1)[...,None]; a[...,:3]=C(0x9A7436)*(1-t)+C(0xCBA766)*t; a[...,3]=m; save(a,DST+'BarBack.png')
    h=36; m,v=cap(w,h,h/2-1); a=np.zeros((h,w,4),np.float32); t=np.clip((v-.47)*14,0,1)[...,None]; c=C(0x96EC50)*(1-t)+C(0x54C01F)*t; e=np.clip((v-.80)*9,0,1)[...,None]; a[...,:3]=c*(1-e)+C(0x3C9C14)*e; a[...,3]=m; save(a,DST+'BarFill.png')
def bust(s=1.25):
    """KorsanGovde.png lombozun icine kirpik; konum onaylanan taslaktaki gibi"""
    b=load(ROOT+'Assets/Spirites/KorsanGovde.png'); H_,W_=b.shape[:2]; n=int(3.0*100*s); y,x=np.mgrid[0:n,0:n]+.5; px=x/s-150+540; py=y/s-150+300   # 1080 olcegi
    w=371.4/1.188889*1.2; u=(px-(568.8-w/2))/w*W_-.5; v=(py-(536.6-w/2))/w*H_-.5; u0=np.clip(np.floor(u),0,W_-2).astype(int); v0=np.clip(np.floor(v),0,H_-2).astype(int); fu=np.clip(u-u0,0,1)[...,None]; fv=np.clip(v-v0,0,1)[...,None]
    P=b.copy(); P[...,:3]*=P[...,3:]; c=(P[v0,u0]*(1-fu)+P[v0,u0+1]*fu)*(1-fv)+(P[v0+1,u0]*(1-fu)+P[v0+1,u0+1]*fu)*fv; ins=((u>-1)&(u<W_)&(v>-1)&(v<H_)).astype(np.float32)[...,None]; c=c*ins
    r=np.hypot(px-540,py-300); k=np.clip((149-r)*s+.5,0,1); c*=k[...,None]; al=c[...,3:]; o=np.where(al>1e-4,c/np.maximum(al,1e-4),0); o[...,3]=al[...,0]; d=np.clip((149-r)/9,0,1); o[...,:3]*=(.55+.45*d)[...,None]; save(o.astype(np.float32),DST+'CaptainBust.png')
# parts.py'ye eklenir: vurus sprite'lari + pencere parcalari
def rot3(rx,ry,rz):
    from mathutils import Euler; return Euler([math.radians(q) for q in (rx,ry,rz)]).to_matrix()
def HammerHit():
    global group; g0=group
    group=lambda ob,rot,loc=(0,0,0),sc=1.: g0(ob,(20,-30,-52),(.42,.40,0),.92)
    hammer(); group=g0; S.camera.location.x=0; S.camera.location.y=0; S.camera.data.ortho_scale=2.9
def CannonFire():
    global group; g0=group; k=[0]; sc=.93; R1=rot3(12,-22,0); b1=Vector((.02,.24,0))
    def g(ob,rot,loc=(0,0,0),s=1.):
        k[0]+=1
        if k[0]==1: return g0(ob,(0,0,3),tuple(b1),s)
        if k[0]==3: return g0(ob,(12,-22,0),(0,0,0),sc)
        return g0(ob,rot,loc,s)
    group=g; cannon(); group=g0; m=R1@(rot3(0,0,3)@Vector((1.12,0,0))+b1)*sc; r=2.95; S.camera.location.x=m.x-.34*r; S.camera.location.y=m.y-.07*r; S.camera.data.ortho_scale=r
def PanelBody():
    """9 dilim: koseler 1.0, orta uzar. 3.0 x 5.0"""
    gold=GOLD(); navyD=mat('nd',0x0E2F68,rough=.9,spec=0); navy=mat('nv',*NAVY,rough=.6,spec=.12,hi=0x74B2FF,lo=0x0E2F68,y=(-2.5,2.4)); w,h=2.84,4.84
    plate('o',rrect(0,0,w,h,1.0),navyD,-.3,.0,.03); plate('r',rrect(0,0,w-.16,h-.16,.92),gold,-.2,.22,.12,[rrect(0,0,w-.56,h-.56,.74)],8); plate('n',rrect(0,0,w-.46,h-.46,.78),navy,-.2,.06,.02); sunrig(); cam(0,0,3.6,5.6)
def PanelSlot():
    gold=GOLD(); brown=LINE(0x8A4A14); cream=mat('cr',*CREAM,rough=.9,spec=0,glow=.36,y=(-1.5,1.5)); w,h=2.4,3.0
    plate('ir',rrect(0,0,w,h,.62),gold,.0,.20,.08,[rrect(0,0,w-.24,h-.24,.50)]); plate('il',rrect(0,0,w-.2,h-.2,.52),brown,.0,.10,.005); plate('ic',rrect(0,0,w-.32,h-.32,.46),cream,.0,.11,.008); sunrig(); cam(0,0,2.8,3.4)
def TitleBoard():
    gold=GOLD(); navyD=mat('nd',0x0E2F68,rough=.9,spec=0); brown=LINE(0x8A4A14); wood=mat('wd',*WOOD,rough=.5,spec=.2,hi=0xE8955A,lo=0x481606,y=(-.55,.85))
    def board(g):
        W2,h=3.55+g,.66+g; up=lambda u:.26*(1-(u/3.55)**2); n=40; r=.24+g*.6; Y=0
        top=[(u,Y+h+up(u)) for u in [W2-r-(2*(W2-r))*i/n for i in range(n+1)]]; bot=[(u,Y-h+up(u)) for u in [-(W2-r)+(2*(W2-r))*i/n for i in range(n+1)]]; e=up(W2-r)
        return arc(W2-r,Y+h-r+e,r,0,90,8)+top[1:-1]+arc(-W2+r,Y+h-r+e,r,90,180,8)+arc(-W2+r,Y-h+r+e,r,180,270,8)+bot[1:-1]+arc(W2-r,Y-h+r+e,r,270,360,8)
    plate('bo',board(.17),navyD,.1,.3,.03); plate('bg',board(.10),gold,.2,.56,.13,(),8); plate('bl',board(-.03),brown,.4,.57,.01); plate('bw',board(-.09),wood,.4,.66,.08); [ball(q*3.15,.09,.66,.10,gold,.8) for q in (-1,1)]; sunrig(); cam(0,.13,8.0,2.4)
def B(w,h,r,dark,lipc,top,bot,hi,lo,view):
    dk=LINE(dark); lip=mat('lip',lipc,lipc,rough=.5,hi=lipc,lo=shade(lipc,.6)); g=mat('gr',top,bot,rough=.4,coat=.2,hi=hi,lo=lo,y=(-.5*h+.3,.5*h-.1))
    plate('o',rrect(0,-.04,w,h,r+.07),dk,-.2,.0,.03); plate('l',rrect(0,-.05,w-.18,h-.20,r),lip,-.1,.16,.06); plate('f',rrect(0,.06,w-.28,h-.42,r-.05),g,.0,.40,.20,(),10); sunrig(); cam(0,0,*view)
def BtnGreen(): B(3.0,1.92,.55,0x0E4A0A,0x259010,0x8EEA40,0x45C01E,0xD6FF9A,0x2A9412,(3.2,2.2))
def BtnRed(): B(3.0,1.92,.55,0x5A0610,0xA40E16,0xFF6450,0xE0242A,0xFFB8A4,0xB01018,(3.2,2.2))
def ToggleOn(): B(1.92,1.92,.50,0x0E4A0A,0x259010,0x8EEA40,0x45C01E,0xD6FF9A,0x2A9412,(2.2,2.2))
def ToggleOff(): B(1.92,1.92,.50,0x2E3440,0x5C6472,0xB4BCC8,0x8790A0,0xE6EBF2,0x646C7C,(2.2,2.2))
_post=post
def post(n,s):
    if n in ('HammerHit','CannonFire'): save(outline(load(RAW+n+'.png'),1.6*s*1.27,0x280E1E,.85),DST+n+'.png')
    elif n=='PanelBody': save(shadow(load(RAW+n+'.png'),14*s,9*s,0x04081A,.55),DST+n+'.png')
    elif n in ('TitleBoard','PanelSlot'): save(shadow(load(RAW+n+'.png'),5*s,6*s,0x05143C,.5),DST+n+'.png')
    elif n.startswith(('Btn','Toggle')): save(shadow(load(RAW+n+'.png'),3*s,4*s,0x05143C,.4),DST+n+'.png')
    elif n=='close': save(shadow(load(RAW+n+'.png'),4*s,4*s,0x04081A,.45),DST+'Close.png')
    else: _post(n,s)
import time
for a in A[1:]:
    n,_,q=a.partition(':'); T=time.time()
    if n in ('bar','bust'): globals()[n](); print('DONE',n,flush=True); continue
    SCALE=float(q or 1.25); OUT=RAW+n+'.png'; bpy.ops.wm.read_factory_settings(use_empty=True); S=bpy.context.scene; globals()[n](); render(); post(n,SCALE); print('DONE',n,round(time.time()-T,1),flush=True)
