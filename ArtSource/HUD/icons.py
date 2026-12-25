# Alt cubuk ikonlari: kirmizi emaye, lacivert kusak, basamakli altin, altin kurukafa, ahsap. blender -b -P icons.py -- ORNEK PARCA:piksel ...
import os
HERE=os.path.dirname(os.path.abspath(__file__))+'/'
exec(open(HERE+'kit.py').read().split('\nimport time\n')[0])
import numpy as np
SUN=Vector((-.42,.78,.46)).normalized()
def paint(name,ramp,edge,seam,rough=.2,metal=0.,coat=0.,glow=.45,ew=.022,ek=.75,ao=.22,spec=.4,pg=.16,spot=None):
    """Elle boyanmis deger basamaklari. ramp: [(isiga donukluk -1..1, renk)], edge: ince parlak kenar, seam: birlesimlerde doygun koyu"""
    m=bpy.data.materials.new(name); m.use_nodes=True; n=m.node_tree.nodes; l=m.node_tree.links; b=n['Principled BSDF']
    for k,v in (('Roughness',rough),('Metallic',metal),('Coat Weight',coat),('Coat Roughness',.06),('Specular IOR Level',spec),('Emission Strength',glow)): b.inputs[k].default_value=v
    g=n.new('ShaderNodeNewGeometry'); bv=n.new('ShaderNodeBevel'); bv.samples=8; bv.inputs[0].default_value=ew
    def dot(a,v):
        d=n.new('ShaderNodeVectorMath'); d.operation='DOT_PRODUCT'; l.new(a,d.inputs[0])
        if isinstance(v,Vector): d.inputs[1].default_value=v
        else: l.new(v,d.inputs[1])
        return d.outputs['Value']
    def rng(v,a,z,p=0.,q=1.):
        r=n.new('ShaderNodeMapRange'); r.interpolation_type='SMOOTHSTEP'; l.new(v,r.inputs['Value'])
        for k,x in (('From Min',a),('From Max',z),('To Min',p),('To Max',q)): r.inputs[k].default_value=x
        return r.outputs[0]
    def mul(a,c): q=n.new('ShaderNodeMath'); q.operation='MULTIPLY'; l.new(a,q.inputs[0]); l.new(c,q.inputs[1]); return q.outputs[0]
    def mix(f,c,h): x=n.new('ShaderNodeMix'); x.data_type='RGBA'; l.new(f,x.inputs[0]); l.new(c,x.inputs[6]); x.inputs[7].default_value=(*lin(h),1); return x.outputs[2]
    def add(a,c,op='ADD'):
        q=n.new('ShaderNodeMath'); q.operation=op
        for i,v in ((0,a),(1,c)):
            if isinstance(v,(int,float)): q.inputs[i].default_value=v
            else: l.new(v,q.inputs[i])
        return q.outputs[0]
    d=add(dot(g.outputs['Normal'],SUN),add(dot(g.outputs['Position'],Vector((-.45,.89,0))),pg,'MULTIPLY')); mr=n.new('ShaderNodeMapRange'); mr.inputs['From Min'].default_value=-1; l.new(d,mr.inputs['Value']); r=n.new('ShaderNodeValToRGB'); r.color_ramp.interpolation='EASE'; e=r.color_ramp.elements
    while len(e)<len(ramp): e.new(.5)
    for q,(p,h) in zip(e,ramp): q.position=(p+1)/2
    for q,(p,h) in zip(e,ramp): q.color=(*lin(h),1)
    l.new(mr.outputs[0],r.inputs[0]); c=r.outputs[0]
    A_=n.new('ShaderNodeAmbientOcclusion'); A_.samples=12; A_.inputs['Distance'].default_value=ao; o=A_.outputs['AO']
    c=mix(rng(o,.82,.38,0,.92),c,seam)
    ed=mul(mul(rng(dot(bv.outputs[0],g.outputs['Normal']),.985,.90,0,ek),rng(o,.72,.92)),rng(d,-.55,.25,.12,1.)); c=mix(ed,c,edge)
    if spot:                                                                        # boyanmis tek genis oval parlama: (x,y merkez, aci, yari en, yari boy, guc)
        x,y,a,w,h,k=spot; a=math.radians(a); N=g.outputs['Normal']; u=Vector((math.cos(a),math.sin(a),0)); v=Vector((-math.sin(a),math.cos(a),0)); p=Vector((x,y,0))
        q=[add(add(dot(N,e),e.dot(p),'SUBTRACT'),z,'DIVIDE') for e,z in ((u,w),(v,h))]; c=mix(rng(add(mul(q[0],q[0]),mul(q[1],q[1])),1.,.0,0,k),c,0xFFE2B8)
        c=mix(mul(rng(dot(N,Vector((.62,-.60,0)).normalized()),.80,1.,0,.36),rng(o,.7,.9)),c,0xFF5A30)   # alt sagda ince yansima kenari
    l.new(c,b.inputs['Base Color']); l.new(c,b.inputs['Emission Color']); return m
RED=lambda coat=.7,spot=None: paint('red',[(-.9,0x7A0416),(-.35,0xB2081C),(.12,0xDE1622),(.55,0xF62E26),(1.,0xFF4A2A)],0xFF9C6C,0x5E0214,rough=.2,coat=coat,glow=.44,spec=0 if spot else .10,spot=spot)
GEMR=lambda: paint('gemr',[(-.55,0x8A0418),(-.10,0xB40A1E),(.30,0xE01A24),(.66,0xF8362A),(.95,0xFF4E2E)],0xFFA468,0x5E0214,rough=.2,coat=.25,glow=.46,spec=.10,ew=.03,ek=.9,pg=.20)
NAV=lambda: paint('blue',[(-.9,0x15348E),(-.35,0x1A43B4),(.15,0x1F5FE0),(.60,0x3580FA),(1.,0x4C98FF)],0xA4D2FF,0x0E2672,rough=.22,coat=.4,glow=.42,spec=.2)
CHAR=lambda: paint('char',[(-.9,0x1A1B2E),(-.30,0x26283E),(.20,0x34364F),(.65,0x4A4E6E),(1.,0x6A7098)],0x98A2D0,0x10111E,rough=.28,coat=.4,glow=.36,spec=.25)
AU=lambda: paint('gold',[(-.85,0x8E3000),(-.35,0xC85800),(.02,0xFA9000),(.40,0xFFB410),(.76,0xFFD838),(1.,0xFFF090)],0xFFF8C8,0x702400,rough=.2,metal=.18,coat=.45,glow=.50,ek=.95)
SKUL=lambda: paint('skul',[(-.8,0xA04400),(-.2,0xE87C04),(.25,0xFFA80E),(.62,0xFFC62C),(1.,0xFFE870)],0xFFFBDC,0x7A2C02,rough=.3,metal=.15,coat=.3,glow=.50,ao=.10)
TIMB=lambda: paint('wood',[(-.8,0x52190C),(-.15,0x7E3018),(.30,0xA24C28),(.62,0xCC6E3C),(1.,0xF09A5C)],0xFFBE84,0x3A0F06,rough=.42,coat=.1,glow=.42,ew=.03,ek=.9)
def BORE():
    """namlu ici: agizda mavi-gri, derinde siyaha yakin; alt ic dudakta altin yansimasi (yerel x = derinlik)"""
    m=bpy.data.materials.new('bore'); m.use_nodes=True; n=m.node_tree.nodes; l=m.node_tree.links; b=n['Principled BSDF']; b.inputs['Roughness'].default_value=.7; b.inputs['Specular IOR Level'].default_value=.1; b.inputs['Emission Strength'].default_value=.75
    t=n.new('ShaderNodeTexCoord'); q=n.new('ShaderNodeSeparateXYZ'); l.new(t.outputs['Object'],q.inputs[0])
    def rg(v,a,z,k=1): r=n.new('ShaderNodeMapRange'); r.interpolation_type='SMOOTHSTEP'; l.new(v,r.inputs['Value']); r.inputs['From Min'].default_value=a; r.inputs['From Max'].default_value=z; r.inputs['To Max'].default_value=k; return r.outputs[0]
    def mx(f,c,h): x=n.new('ShaderNodeMix'); x.data_type='RGBA'; l.new(f,x.inputs[0]); l.new(c,x.inputs[6]) if not isinstance(c,int) else setattr(x.inputs[6],'default_value',(*lin(c),1)); x.inputs[7].default_value=(*lin(h),1); return x.outputs[2]
    w=n.new('ShaderNodeMath'); w.operation='MULTIPLY'; l.new(rg(q.outputs['X'],.86,1.04,.8),w.inputs[0]); l.new(rg(q.outputs['Y'],.02,-.30),w.inputs[1])
    c=mx(w.outputs[0],mx(rg(q.outputs['X'],.66,1.08),0x05071A,0x3A4670),0xD88018); l.new(c,b.inputs['Base Color']); l.new(c,b.inputs['Emission Color']); return m
DARK=lambda c=0x0A1238: mat('dark',c,c,rough=.8,spec=0,hi=c,lo=c,glow=.6)
def crisp(o,bev,ang=24,seg=2):
    [setattr(p,'use_smooth',True) for p in o.data.polygons]; b=o.modifiers.new('b','BEVEL'); b.width=bev; b.segments=seg; b.limit_method='ANGLE'; b.angle_limit=math.radians(ang); b.harden_normals=True; return o
def turn(prof,m,axis='x',bev=.02,seg=80,n=4): return crisp(lathe(prof,m,seg,axis),bev,24,n)
def prism(prof,m,cut=.58,bev=.03,axis='x',seg=2):
    """x boyunca pahli kare kesit: (boy, yari genislik)"""
    q=[(1,-cut),(1,cut),(cut,1),(-cut,1),(-1,cut),(-1,-cut),(-cut,-1),(cut,-1)]; v=[];f=[];k=8
    for a,r in prof: v+=[(a,r*y,r*z) if axis=='x' else (r*y,a,r*z) for y,z in q]
    for i in range(len(prof)-1): f+=[(i*k+s,(i+1)*k+s,(i+1)*k+(s+1)%k,i*k+(s+1)%k) for s in range(k)]
    f+=[tuple(range(k)),tuple(range((len(prof)-1)*k,len(prof)*k))]; o=mesh_from(v,f,m); import bmesh; b=bmesh.new(); b.from_mesh(o.data); bmesh.ops.recalc_face_normals(b,faces=b.faces); b.to_mesh(o.data); b.free(); return crisp(o,bev,18,seg)
def skull(m,dk,size,base=lambda x,y:0*x,h=.10,N=420,simple=False):
    """Kabartma kurukafa: isaretli uzaklik alanindan yontulur. size = yukseklik"""
    g=np.linspace(-.62,.62,N); X,Y=np.meshgrid(g,g)
    ell=lambda x,y,a,b:(np.hypot((X-x)/a,(Y-y)/b)-1)*min(a,b)
    box=lambda x,y,a,b,r:np.hypot(np.maximum(np.abs(X-x)-a+r,0),np.maximum(np.abs(Y-y)-b+r,0))+np.minimum(np.maximum(np.abs(X-x)-a+r,np.abs(Y-y)-b+r),0)-r
    smin=lambda a,b,k:np.minimum(a,b)-np.maximum(k-np.abs(a-b),0)**2/(4*k)
    d=smin(ell(0,.12,.50,.40),box(0,-.31,.265,.20,.07),.10); ax=np.abs(X)
    eye=(np.hypot((ax-.215)*.95+(Y-.02)*.18,(Y-.02)*1.02-(ax-.215)*.18)-.158); nose=np.maximum(ax*.88+(Y+.135)*.5-.045,-(Y+.235)); teeth=np.maximum(np.minimum(np.abs(ax-.088),9)-.021,Y+.335)
    if simple:                                                                      # tactaki gibi: iri iki goz, dis ve burun yok
        d=smin(ell(0,.10,.53,.42),box(0,-.29,.25,.20,.16),.22); eye=np.hypot(ax-.215,(Y-.01)*.92)-.165; nose=eye; teeth=eye
    hole=np.minimum(np.minimum(eye,nose),teeth); s=lambda t:np.clip(t,0,1)**2*(3-2*np.clip(t,0,1))
    H=h*(1.05*np.where(d<0,np.sqrt(np.clip(1-(1-np.clip(-d/.13,0,1))**2,0,1)),np.clip(-d/.055,-.8,0)) if simple else .62*np.clip(-d/.055,-.8,1)+.55*np.sqrt(np.clip(-d/.42,0,1))); H+=(0 if simple else h*.22)*np.exp(-(eye-.03)**2/.0016)*s((Y+.02)/.10)*s((-d-.03)/.05)
    H=np.where(d<0,H-(h*.85)*1.02*s((.012-hole)/.035),H); H-=np.clip(d/.05,0,1)*.12; x,y=X*size,Y*size; Z=base(x,y)+H
    v=np.stack([x,y,Z],-1).reshape(-1,3).tolist(); i=np.arange(N*N).reshape(N,N); keep=d[:-1,:-1]<.05; f=np.stack([i[:-1,:-1],i[:-1,1:],i[1:,1:],i[1:,:-1]],-1)[keep]; o=mesh_from(v,f.tolist(),m); o.data.materials.append(dk)
    mi=(hole[:-1,:-1]<-.010)[keep]; o.data.polygons.foreach_set('material_index',mi.astype(np.int32)); return o
def rope(path,m,r=.05,turns=9,strands=3,a0=0.,a1=1.):
    """egri boyunca burulmus halat"""
    P=[Vector(p) for p in path]; N=len(P); o=[]
    for s in range(strands):
        q=[]
        for i in range(int(a0*(N-1)),int(a1*(N-1))+1):
            t=(P[min(i+1,N-1)]-P[max(i-1,0)]).normalized(); u=t.cross(Vector((.3,.2,1))).normalized(); w=t.cross(u); a=2*math.pi*(turns*i/(N-1)+s/strands); q.append(tuple(P[i]+(u*math.cos(a)+w*math.sin(a))*r*.62))
        o.append(tube('rope',q,m,r*.62,0,False,4)); o[-1].data.use_fill_caps=True
    return o
def star(m,R=.36,k=.36,h=.12,w=.05):
    """dort koseli pusula yildizi: her kol iki sert yuzeyli, altta dik kenar"""
    v=[(0,0,h)]; f=[]
    for i in range(8): a=math.pi/4*i; r=R if i%2==0 else R*k; v.append((r*math.cos(a),r*math.sin(a),w))
    v+=[(x,y,-.06) for x,y,z in v[1:]]
    for i in range(8): j=(i+1)%8; f+=[(0,1+i,1+j),(1+i,9+i,9+j,1+j)]
    o=mesh_from(v,f+[tuple(range(16,8,-1))],m); return crisp(o,.014,18)
def flame(at,sc=1.):
    """tombul uc katli alev: S kivrimli govde, iki yuvarlak yan dil; ic ice dolgun katmanlar"""
    N=300; X,Y=np.meshgrid(np.linspace(-.55,.60,N),np.linspace(-.35,1.05,N)); ob=[]
    def lick(P,r0,r1,pw=1.2,M=60):
        D=np.full(X.shape,9.)
        for i in range(M):
            t=i/(M-1); u=1-t; x,y=[u**3*P[0][k]+3*u*u*t*P[1][k]+3*u*t*t*P[2][k]+t**3*P[3][k] for k in (0,1)]; D=np.minimum(D,np.hypot(X-x,Y-y)-(r1+(r0-r1)*(1-t**pw)))
        return D
    sm=lambda a,b,k:np.minimum(a,b)-np.maximum(k-np.abs(a-b),0)**2/(4*k)
    out=sm(lick([(0,.02),(-.24,.30),(.20,.44),(.08,.74)],.30,.07),lick([(.10,.02),(.28,.10),(.36,.24),(.31,.42)],.18,.07),.08)
    old=sm(sm(lick([(0,.02),(-.20,.30),(.20,.46),(.10,.80)],.27,.05),lick([(-.10,.02),(-.26,.10),(-.33,.24),(-.29,.40)],.17,.05),.05),lick([(.10,.02),(.26,.10),(.36,.30),(.31,.52)],.17,.05),.05)
    mid=sm(lick([(0,-.02),(-.13,.20),(.13,.32),(.07,.55)],.185,.03),lick([(.07,-.02),(.17,.08),(.22,.16),(.20,.29)],.10,.028),.04)
    core=lick([(0,-.05),(-.07,.08),(.07,.16),(.03,.29)],.105,.028)
    for D,z,h,lo,hi in ((out,0,.14,0xFF7A10,0xF4440C),(mid,.13,.06,0xFFE050,0xFFC020)):
        m=bpy.data.materials.new('alev'); m.use_nodes=True; n=m.node_tree.nodes; l=m.node_tree.links; p=n['Principled BSDF']; p.inputs['Base Color'].default_value=(0,0,0,1); p.inputs['Specular IOR Level'].default_value=0; p.inputs['Emission Strength'].default_value=1
        t=n.new('ShaderNodeTexCoord'); q=n.new('ShaderNodeSeparateXYZ'); l.new(t.outputs['Object'],q.inputs[0]); r=n.new('ShaderNodeMapRange'); r.inputs['From Min'].default_value=-.05; r.inputs['From Max'].default_value=.75 if z==0 else .5; l.new(q.outputs['Y'],r.inputs['Value'])
        x=n.new('ShaderNodeMix'); x.data_type='RGBA'; l.new(r.outputs[0],x.inputs[0]); x.inputs[6].default_value=(*lin(lo),1); x.inputs[7].default_value=(*lin(hi),1)
        g=n.new('ShaderNodeNewGeometry'); d=n.new('ShaderNodeVectorMath'); d.operation='DOT_PRODUCT'; l.new(g.outputs['Normal'],d.inputs[0]); d.inputs[1].default_value=Vector((-.6,.75,0)); w=n.new('ShaderNodeMapRange'); w.inputs['From Min'].default_value=.25; w.inputs['From Max'].default_value=.7; w.inputs['To Max'].default_value=.6; l.new(d.outputs['Value'],w.inputs['Value'])
        k=n.new('ShaderNodeMix'); k.data_type='RGBA'; l.new(w.outputs[0],k.inputs[0]); l.new(x.outputs[2],k.inputs[6]); k.inputs[7].default_value=(*lin(0xFFD060 if z==0 else 0xFFF6B0),1); l.new(k.outputs[2],p.inputs['Emission Color'])
        c=np.clip(-D/.07,-.3,1); Z=z+h*np.where(c>0,np.sqrt(np.maximum(1-(1-c)**2,0)),c*2); i=np.arange(N*N).reshape(N,N); f=np.stack([i[:-1,:-1],i[:-1,1:],i[1:,1:],i[1:,:-1]],-1)[D[:-1,:-1]<.004]
        o=mesh_from(np.stack([X,Y,Z],-1).reshape(-1,3).tolist(),f.tolist(),m); o.location=at; o.scale=(sc*1.0,sc,sc); ob.append(o)
        import bmesh; b=bmesh.new(); b.from_mesh(o.data); bmesh.ops.delete(b,geom=[e for e in b.verts if not e.link_faces],context='VERTS'); b.to_mesh(o.data); b.free()
    return ob
def light():
    """yayilan isik yumusak; parlak yuzeyler karanlik gokyuzunde tek net serit gorur (yikanmis pembe parlama olmaz)"""
    W=bpy.data.worlds.new('w'); S.world=W; W.use_nodes=True; n=W.node_tree.nodes; l=W.node_tree.links; g=n.new('ShaderNodeTexCoord'); s=n.new('ShaderNodeSeparateXYZ'); m=n.new('ShaderNodeMapRange'); m.inputs['From Min'].default_value=-1; l.new(g.outputs['Generated'],s.inputs[0]); l.new(s.outputs['Y'],m.inputs['Value'])
    def ramp(st):
        r=n.new('ShaderNodeValToRGB'); e=r.color_ramp.elements
        while len(e)<len(st): e.new(.5)
        for q,(p,c) in zip(e,st): q.position=p
        for q,(p,c) in zip(e,st): q.color=(*c,1)
        l.new(m.outputs[0],r.inputs[0]); return r.outputs[0]
    d=ramp([(.15,(.10,.11,.20)),(.5,(.26,.28,.36)),(.9,(.9,.9,.92))]); r=ramp([(.30,(.10,.10,.16)),(.62,(.16,.16,.20)),(.74,(.22,.21,.20)),(.80,(1.5,1.4,1.2)),(.90,(1.5,1.4,1.2)),(.96,(.3,.3,.3))])
    q=n.new('ShaderNodeLightPath'); x=n.new('ShaderNodeMix'); x.data_type='RGBA'; l.new(q.outputs['Is Glossy Ray'],x.inputs[0]); l.new(d,x.inputs[6]); l.new(r,x.inputs[7]); l.new(x.outputs[2],n['Background'].inputs[0]); n['Background'].inputs[1].default_value=.55
    area((-3.0,4.6,5.2),1.3,175,(1,.97,.90),shape=(1.5,.8)); o=area((4.6,.6,1.4),2.0,70,(.72,.86,1),shape=(.45,1.8)); o=area((0,2,9),5,55,(1,.98,.95)); o.visible_glossy=False
    S.view_settings.look='None'
def hammer():
    """az ve iri parca: mavi govde, iki altin bilezik, iki kirmizi bas, duz ahsap sap"""
    rd,nv,au,wd=GEMR(),NAV(),AU(),TIMB(); ob=[prism([(-.5,.54),(.5,.54)],nv,.56,.12,seg=6)]
    for s in (-1,1): P=lambda p:[(s*a,r) for a,r in p]; ob+=[prism(P([(.36,.65),(.62,.65)]),au,.56,.10,seg=6),prism(P([(.58,.71),(1.12,.71)]),rd,.56,.16,seg=8)]
    ob+=[turn([(-.72,0),(-.72,.30),(-.46,.30),(-.46,0)],au,'y',.07,n=6),turn([(-1.86,0),(-1.86,.25),(-.68,.20),(-.68,0)],wd,'y',.05),turn([(-2.10,0),(-2.10,.33),(-1.76,.33),(-1.76,0)],au,'y',.10,n=6)]
    group(ob,(20,-30,-33),(0,.5,0),.92); light(); cam(0,0,3.2,3.2)
def soft(p,r,n=8):
    """kapali cokgenin koselerini yuvarlar"""
    o=[]
    for i in range(len(p)):
        a,b,c=[Vector(p[k%len(p)]) for k in (i-1,i,i+1)]; d=min(r,(a-b).length*.45,(c-b).length*.45); u=b+(a-b).normalized()*d; w=b+(c-b).normalized()*d; o+=[tuple(u*(1-t)**2+b*2*t*(1-t)+w*t*t) for t in [k/n for k in range(n+1)]]
    return o
def cannon():
    """tombul mavi namlu, altin agiz ve iki bilezik, tek parca kundak, iki sade teker"""
    nv,au,wd,rd=NAV(),AU(),TIMB(),GEMR(); hole=BORE()
    ob=[turn([(-1.10,0),(-1.10,.44),(-.92,.62),(-.55,.62),(.80,.44),(.80,.39)],nv,bev=.10,n=8),turn([(.70,.40),(.70,.60),(1.12,.60),(1.12,.40),(.90,.38)],au,bev=.08,n=6),lathe([(.45,0),(.45,.375),(1.06,.40)],hole)]
    ob+=[turn([(a,.3),(a,r),(a+.19,r),(a+.19,.3)],au,bev=.06,n=6) for a,r in ((-.70,.69),(.08,.605))]
    ob+=[turn([(-1.44,0),(-1.44,.18),(-1.16,.18),(-1.0,.30),(-1.0,0)],au,bev=.10,n=6)]
    b=group(ob,(0,0,13),(.02,.30,0)); car=[]
    for s in (-1,1):
        p=soft([(-1.14,-.80),(.86,-.80),(.86,-.34),(.52,.04),(-.16,.04),(-.56,-.38),(-1.14,-.46)],.16); car.append(plate('side',p,wd,s*.52-.13,s*.52+.13,.06,(),5))
        for x,r in ((-.70,.37),(.46,.39)):
            w=[turn([(s*.66,0),(s*.66,r),(s*.92,r),(s*.92,0)],au,'z',.07,n=6),turn([(s*.86,0),(s*.86,r-.13),(s*.955,r-.13),(s*.955,0)],rd,'z',.035)]
            for q in w: q.location=(x,-.84,0); car.append(q)
    for x in (-.70,.46): a=turn([(-.7,0),(-.7,.08),(.7,.08),(.7,0)],wd,'z'); a.location=(x,-.84,0); car.append(a)
    car.append(plate('bed',rrect(-.16,-.62,1.8,.24,.02),wd,-.45,.45,.02)); c=group(car,(0,0,0)); group([b,c],(17,-27,2),(.05,.18,0),.93); light(); cam(0,0,3.2,3.2)
def bomb():
    """tahtadaki bombanin sadesi: kirmizi govde, koyu kusak, iri gozlu altin kurukafa, tek parca kapak"""
    rd,nv,au,dk=RED(0,(-.60,.36,56,.34,.17,.88)),CHAR(),AU(),DARK(); cr=paint('hemp',[(-.8,0xB07A40),(0,0xE8BC7C),(.7,0xFFE8B8),(1.,0xFFF4D8)],0xFFF8E0,0x6A300C,rough=.6,glow=.36,spec=.1)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=96,ring_count=48,radius=1); s=bpy.context.object; bpy.ops.object.shade_smooth(); s.data.materials.append(rd); ob=[s]
    ob.append(turn([(-.17,.9),(-.17,1.07),(.17,1.07),(.17,.9)],nv,'y',.05,96,6)); ob+=[turn([(.70,.45),(.70,.66),(1.02,.66),(1.02,.44),(1.24,.44),(1.24,0)],au,'y',.08,n=6)]
    md=[turn([(.60,0),(.60,.66),(1.12,.66),(1.12,0)],nv,'z',.09,n=6)]
    md.append(skull(SKUL(),dk,1.02,base=lambda x,y:1.11+0*x,h=.12,simple=True)); ob.append(group(md,(-9,3,0),(0,0,.06),.90))
    P=[(.32*t*t,1.16+.40*math.sin(t*1.45),.10*t) for t in [i/40 for i in range(41)]]; o=tube('fitil',P,cr,.125,0,False,8); o.data.use_fill_caps=True; ob.append(o)
    g=group(ob,(17,13,-12),(0,-.3,0),.92); light(); cam(0,0,3.2,3.2); bpy.context.view_layer.update(); x,y,z=g.matrix_world@Vector(P[-1])
    flame((x+.04,y+.03,z+.22),.80)
p_=open(HERE+'parts.py').read(); exec('import numpy as np\n'+p_[p_.index('def load(p)'):p_.index('def straight')]+p_[p_.index('def rot3'):p_.index('def PanelBody')])
def HammerHit():
    """yeni kafa daha iri: sap ucu yerinde kalacak sekilde kucultulur, kare kenarina degmez"""
    global group; g0=group
    group=lambda ob,rot,loc=(0,0,0),sc=1.: g0(ob,(20,-30,-52),(.27,.23,0),.80)
    hammer(); group=g0; S.camera.location.x=0; S.camera.location.y=0; S.camera.data.ortho_scale=2.9
def fit(fill):
    """kamera gorunen kutuya oturur: en uzun kenar karenin fill kadari"""
    bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get(); X=[];Y=[]
    for o in S.objects:
        if o.type in ('MESH','CURVE'):
            e=o.evaluated_get(dg); m=e.to_mesh(); [(X.append(q.x),Y.append(q.y)) for q in (o.matrix_world@v.co for v in m.vertices)]; e.to_mesh_clear()
    S.camera.location.x=(min(X)+max(X))/2; S.camera.location.y=(min(Y)+max(Y))/2; S.camera.data.ortho_scale=max(max(X)-min(X),max(Y)-min(Y))/fill
import time
for a in A[1:]:
    PART,px=a.split(':'); px=int(px); OUT=HERE+'r/new_'+PART+'.png'; T=time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); S=bpy.context.scene; SCALE=1; globals()[PART](); hit=PART in ('HammerHit','CannonFire')
    if not hit: fit(.88)
    S.render.resolution_x=S.render.resolution_y=px; render(); k=px/256; im=outline(load(OUT),1.1*k,0x120A14,.55)
    if not hit: im=shadow(im,7*k,5*k,0x043250,.55)
    save(im,OUT); print('DONE',PART,round(time.time()-T,1),flush=True)
