# Oyun ekrani UI seti. blender -b -P kit.py -- out.png PART scale samples
# Birim: 100 px (1080 genislik). Kamera dik bakar, isik hep ust-on.
import bpy, math, os, sys
from mathutils import Vector, Matrix
A=sys.argv[sys.argv.index('--')+1:]; SAMP=int(A[0])
ROOT=os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'../..'))+'/'
def lin(h): 
    v=[((h>>s)&255)/255 for s in (16,8,0)]; return tuple(c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4 for c in v)
# ------------------------------------------------------------ malzemeler
def shade(h,k,sat=1.):
    import colorsys
    r,g,b=[((h>>q)&255)/255 for q in (16,8,0)]; H,S_,V=colorsys.rgb_to_hsv(r,g,b); V=V*k if k<=1 else V+(1-V)*(k-1); r,g,b=colorsys.hsv_to_rgb(H,min(1,S_*sat),min(1,V)); return (round(r*255)<<16)|(round(g*255)<<8)|round(b*255)
def mat(name,top,bot=None,rough=.45,metal=0.,coat=.0,y=(0,1),spec=.25,hi=None,lo=None,glow=.42):
    """Elle boyanmis gibi: govde y gecisi, yukari bakan kenar acik (hi), asagi bakan kenar koyu (lo)"""
    m=bpy.data.materials.new(name); m.use_nodes=True; n=m.node_tree.nodes; l=m.node_tree.links; b=n['Principled BSDF']
    b.inputs['Roughness'].default_value=rough; b.inputs['Metallic'].default_value=metal; b.inputs['Coat Weight'].default_value=coat; b.inputs['Coat Roughness'].default_value=.10; b.inputs['Specular IOR Level'].default_value=spec
    bot=top if bot is None else bot; hi=shade(top,1.5,.62) if hi is None else hi; lo=shade(bot,.55,1.1) if lo is None else lo
    g=n.new('ShaderNodeNewGeometry')
    def sep(o): q=n.new('ShaderNodeSeparateXYZ'); l.new(g.outputs[o],q.inputs[0]); return q.outputs['Y']
    def rng(v,a,z): r=n.new('ShaderNodeMapRange'); r.interpolation_type='SMOOTHSTEP'; r.inputs['From Min'].default_value=a; r.inputs['From Max'].default_value=z; l.new(v,r.inputs['Value']); return r.outputs[0]
    def mix(f,p,q):
        c=n.new('ShaderNodeMix'); c.data_type='RGBA'; l.new(f,c.inputs[0])
        for i,v in ((6,p),(7,q)):
            if isinstance(v,int): c.inputs[i].default_value=(*lin(v),1)
            else: l.new(v,c.inputs[i])
        return c.outputs[2]
    N=sep('Normal'); c=mix(rng(sep('Position'),*y),bot,top); c=mix(rng(N,.12,.72),c,hi); neg=n.new('ShaderNodeMath'); neg.operation='MULTIPLY'; neg.inputs[1].default_value=-1; l.new(N,neg.inputs[0]); c=mix(rng(neg.outputs[0],.12,.80),c,lo)
    l.new(c,b.inputs['Base Color']); l.new(c,b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=glow; return m
# ------------------------------------------------------------ sekiller
def arc(cx,cy,r,a0,a1,n=24): return [(cx+r*math.cos(math.radians(a0+(a1-a0)*i/n)),cy+r*math.sin(math.radians(a0+(a1-a0)*i/n))) for i in range(n+1)]
def rrect(cx,cy,w,h,r,n=12):
    x,y=w/2-r,h/2-r; return arc(cx+x,cy+y,r,0,90,n)+arc(cx-x,cy+y,r,90,180,n)+arc(cx-x,cy-y,r,180,270,n)+arc(cx+x,cy-y,r,270,360,n)
def squircle(cx,cy,w,h,p=4.2,n=96):
    o=[]
    for i in range(n):
        a=2*math.pi*i/n; c,s=math.cos(a),math.sin(a); o.append((cx+w/2*math.copysign(abs(c)**(2/p),c),cy+h/2*math.copysign(abs(s)**(2/p),s)))
    return o
def curve(name,paths,closed=True,dim='2D'):
    c=bpy.data.curves.new(name,'CURVE'); c.dimensions=dim
    for p in paths:
        s=c.splines.new('POLY'); s.points.add(len(p)-1)
        for q,v in zip(s.points,p): q.co=(v[0],v[1],v[2] if len(v)>2 else 0,1)
        s.use_cyclic_u=closed; s.use_smooth=True
    o=bpy.data.objects.new(name,c); S.collection.objects.link(o); return o
def plate(name,path,m,z0,z1,bev=.05,holes=(),seg=5):
    """z0..z1 arasi levha, on kenari yuvarlak"""
    o=curve(name,[path,*holes]); c=o.data; c.fill_mode='BOTH'; t=(z1-z0)/2; bev=min(bev,t); c.extrude=t-bev; c.bevel_depth=bev; c.bevel_resolution=seg; c.offset=-bev; o.location.z=(z0+z1)/2; c.materials.append(m); return o
def tube(name,path,m,r,z,closed=True,seg=6):
    o=curve(name,[path],closed,'3D'); c=o.data; c.fill_mode='FULL'; c.bevel_depth=r; c.bevel_resolution=seg; o.location.z=z; c.materials.append(m); return o
def ball(x,y,z,r,m,sz=1.):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32,ring_count=16,radius=r,location=(x,y,z)); o=bpy.context.object; o.scale.z=sz; bpy.ops.object.shade_smooth(); o.data.materials.append(m); return o
def smooth_corners(p,k,n=10):
    """acik yolda sert koseleri yumusat: k=[(indeks,mesafe)]"""
    o=[]; K=dict(k)
    for i,q in enumerate(p):
        if i not in K: o.append(q); continue
        d=K[i]
        def walk(step):
            rem=d; j=i; cur=Vector(p[i])
            while 0<=j+step<len(p):
                nx=Vector(p[j+step]); L=(nx-cur).length
                if L>=rem: return cur+(nx-cur)*(rem/L),j+step
                rem-=L; cur=nx; j+=step
            return cur,j
        a,ia=walk(-1); b,ib=walk(1); o=[v for v in o if v in p[:ia+1]]; c=Vector(q)
        for t in range(n+1): t/=n; o.append(tuple(a*(1-t)**2+c*2*t*(1-t)+b*t*t))
        K['skip']=ib
    return o
# ------------------------------------------------------------ isik, kamera
def area(loc,size,power,col=(1,1,1),tgt=(0,0,0),shape=(1,1)):
    d=bpy.data.lights.new('a','AREA'); d.shape='RECTANGLE'; d.size,d.size_y=size*shape[0],size*shape[1]; d.energy=power; d.color=col; o=bpy.data.objects.new('a',d); S.collection.objects.link(o); o.location=loc; o.rotation_euler=(Vector(tgt)-Vector(loc)).to_track_quat('-Z','Y').to_euler(); return o
def rig(cx,cy,w,h,k=1.):
    W=bpy.data.worlds.new('w'); S.world=W; W.use_nodes=True; n=W.node_tree.nodes; l=W.node_tree.links
    # ustten aydinlik, alttan serin
    g=n.new('ShaderNodeTexCoord'); s=n.new('ShaderNodeSeparateXYZ'); r=n.new('ShaderNodeValToRGB'); m=n.new('ShaderNodeMapRange'); m.inputs['From Min'].default_value=-1; l.new(g.outputs['Generated'],s.inputs[0]); l.new(s.outputs['Y'],m.inputs['Value']); l.new(m.outputs[0],r.inputs[0]); e=r.color_ramp.elements; e[0].position=.2; e[0].color=(.16,.17,.26,1); e[1].position=.85; e[1].color=(1,.98,.94,1); x=e.new(.5); x.color=(.50,.51,.56,1); l.new(r.outputs[0],n['Background'].inputs[0]); n['Background'].inputs[1].default_value=.42
    u=max(w,h)
    area((cx-1.5,cy+7,7),5,470*k,(1,.97,.92),(cx,cy,0),(2.2,1)); area((cx,cy+1,12),7,150*k,(1,1,1),(cx,cy,0))
def cam(cx,cy,w,h):
    d=bpy.data.cameras.new('c'); d.type='ORTHO'; d.ortho_scale=max(w,h); o=bpy.data.objects.new('c',d); S.collection.objects.link(o); o.location=(cx,cy,30); d.clip_end=100; S.camera=o
    S.render.resolution_x=round(w*100*SCALE); S.render.resolution_y=round(h*100*SCALE)
def render():
    S.render.engine='CYCLES'; p=bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type='METAL'; p.kernel_optimization_level='OFF'; p.get_devices()
    for d in p.devices: d.use=d.type=='METAL'
    S.cycles.device='GPU'; S.cycles.samples=SAMP; S.cycles.use_denoising=True; S.cycles.max_bounces=5; S.render.film_transparent=True; S.view_settings.view_transform='Standard'; S.render.image_settings.file_format='PNG'; S.render.image_settings.color_mode='RGBA'; S.render.filepath=OUT; bpy.ops.render.render(write_still=True)
# ------------------------------------------------------------ ortak palet
GOLD=lambda **k: mat('gold',0xFFB21C,0xFFB21C,rough=.28,coat=.25,hi=0xFFE672,lo=0xB85406,glow=.34,**k)
LINE=lambda c=0x5A2408: mat('line',c,c,rough=.9,spec=0,hi=c,lo=c)
NAVY=(0x2769C8,0x14428F); WOOD=(0xA8481E,0x7C2E10); CREAM=(0xFFF8E4,0xFBE6B8)
def groove(xs,y,z,dark,lite):
    plate('g',rrect((xs[0]+xs[1])/2,y,xs[1]-xs[0],.035,.017,3),dark,z-.02,z+.004,.002); plate('g2',rrect((xs[0]+xs[1])/2,y-.03,xs[1]-xs[0],.022,.011,3),lite,z-.02,z+.004,.002)

def header():
    """y: 0 ekran ustu, asagi eksi. Lomboz merkezi (0,-3)"""
    H=5.6; gold=GOLD(); navy=mat('navy',*NAVY,rough=.6,spec=.12,hi=0x74B2FF,lo=0x0E2F68,y=(-5.1,-.2)); navyD=mat('navyD',0x12397A,rough=.8,spec=0); navyL=mat('navyL',0x5C9FF0,rough=.8,spec=0)
    cy,R,edge=-3.0,2.14,-4.5; dx=math.sqrt(R*R-(edge-cy)**2); a=math.degrees(math.atan2(edge-cy,dx))
    # kuspeste: duz gider, lombozun altindan dolasir
    ar=arc(0,cy,R,180-a,360+a,60); L=(-dx,edge); k=.42
    def fil(corner,arcpts,sgn):
        p0=Vector((corner[0]+sgn*k*1.25,edge)); j=min(range(len(arcpts)),key=lambda i:abs((Vector(arcpts[i])-Vector(corner)).length-k)); return p0,j
    p0,j0=fil(L,ar[:30],-1); p1,j1=fil((dx,edge),ar,1); j1=len(ar)-1-j0
    bz=lambda p,c,q:[tuple(p*(1-t)**2+Vector(c)*2*t*(1-t)+q*t*t) for t in [i/12 for i in range(13)]]
    low=[(-6,edge)]+bz(p0,L,Vector(ar[j0]))+ar[j0+1:j1]+bz(Vector(ar[j1]),(dx,edge),p1)+[(6,edge)]
    plate('hull',[(-6,.6)]+low+[(6,.6)],navy,-.5,0,.05)
    for y in (-.95,-3.95): 
        for xs in ((-6,6),): groove(xs,y,0,navyD,navyL)
    for x,y0,y1 in ((-2.62,-.95,.6),(3.05,-.95,.6),(-1.98,-3.95,-.95),(1.98,-3.95,-.95)):
        plate('j',rrect(x,(y0+y1)/2,.03,y1-y0-.03,.014,3),navyD,-.02,.004,.002)
        if y1>0: [ball(x+d,q,0,.034,navyD,.6) for d in (-.14,.14) for q in (-.22,-.76)]
    tube('rail',low,gold,.105,.0,False); 
    inner=[(x,y+.0) for x,y in low]
    # lomboz
    ring=GOLD()
    plate('ringBack',arc(0,cy,1.93,0,360,96)[:-1],navyD,-.1,.05,.03,[arc(0,cy,1.6,0,360,96)[:-1]]); plate('ring',arc(0,cy,1.86,0,360,96)[:-1],ring,0,.30,.14,[arc(0,cy,1.50,0,360,96)[:-1]],8)
    for i in range(8): t=math.radians(22.5+45*i); ball(1.68*math.cos(t),cy+1.68*math.sin(t),.25,.078,ring,.7)
    plate('ringLine',arc(0,cy,1.56,0,360,96)[:-1],LINE(0x0B3E66),-.1,.03,.005,[arc(0,cy,1.455,0,360,96)[:-1]]); sea=mat('sea',0x7BEBEA,0x1187AE,rough=.9,y=(cy-1.5,cy+1.2),spec=0); plate('glass',arc(0,cy,1.56,0,360,96)[:-1],sea,-.1,.02,.01)
    # kartlar
    cream=mat('cream',*CREAM,rough=.9,y=(-4.15,-1.7),spec=0,glow=.5); wood=mat('wood',*WOOD,rough=.5,spec=.2,hi=0xE8955A,lo=0x481606,y=(-1.85,-1.2)); brown=LINE(0x8A4A14)
    for s in (-1,1):
        x=s*3.56; w=2.86; y0,y1=-4.14,-1.55; cyy=(y0+y1)/2
        plate('cardOut',rrect(x,cyy,w+.09,y1-y0+.09,.40),navyD,-.05,.06,.02); plate('cardRim',rrect(x,cyy,w,y1-y0,.36),gold,-.05,.17,.08,[rrect(x,cyy,w-.25,y1-y0-.25,.24)]); plate('cardLine',rrect(x,cyy,w-.2,y1-y0-.2,.26),brown,-.06,.075,.005); plate('card',rrect(x,cyy,w-.32,y1-y0-.32,.21),cream,-.06,.085,.008)
        # isim tabelasi: hafif kavisli, uclari yumusak
        def board(g,yo=0):
            W2,h=1.55+g,.31+g; up=lambda u:.10*(1-(u/1.55)**2); n=24; r=.13+g*.6
            top=[(x+u,-1.52+yo+h+up(u)) for u in [W2-r-(2*(W2-r))*i/n for i in range(n+1)]]; bot=[(x+u,-1.52+yo-h+up(u)) for u in [-(W2-r)+(2*(W2-r))*i/n for i in range(n+1)]]
            e=up(W2-r); return arc(x+W2-r,-1.52+yo+h-r+e,r,0,90,8)+top[1:-1]+arc(x-W2+r,-1.52+yo+h-r+e,r,90,180,8)+arc(x-W2+r,-1.52+yo-h+r+e,r,180,270,8)+bot[1:-1]+arc(x+W2-r,-1.52+yo-h+r+e,r,270,360,8)
        plate('boardRim',board(.06),gold,.1,.34,.08); plate('boardLine',board(-.005),brown,.2,.345,.01); plate('board',board(-.045),wood,.2,.41,.05); [ball(x+q*1.33,-1.52+.03,.40,.052,gold,.8) for q in (-1,1)]
    rig(0,-2.6,10.8,H); cam(0,-H/2,10.8,H)

def footer():
    H=3.4; gold=GOLD(); navy=mat('navy',*NAVY,rough=.6,spec=.12,hi=0x74B2FF,lo=0x0E2F68,y=(-3.4,-.2)); navyD=mat('navyD',0x12397A,rough=.8,spec=0); navyL=mat('navyL',0x5C9FF0,rough=.8,spec=0)
    e=-.45; plate('hull',[(-6,e),(6,e),(6,-4),(-6,-4)],navy,-.5,0,.05); tube('rail',[(-6,e),(6,e)],gold,.105,0,False); groove((-6,6),-2.72,0,navyD,navyL)
    tray=mat('tray',0x5CE2E4,0x1FA8C9,rough=.45,coat=.2,y=(-2.45,-.7),spec=.2,hi=0xC4FBF4,lo=0x0C6A96); tl=LINE(0x0A3F6B)
    for x in (-1.75,.85,3.45):
        c=(x,-1.52); plate('o',squircle(*c,2.24,2.18),navyD,-.05,.04,.02); plate('rim',squircle(*c,2.14,2.08),gold,-.05,.24,.10,[squircle(*c,1.84,1.78)],8); plate('l',squircle(*c,1.92,1.86),tl,-.06,.05,.01); plate('back',squircle(*c,1.80,1.74),tray,-.40,.26,.20,(),10)
    # ayarlar: tek kabarik dugme, digerlerinden kucuk
    c=(-4.22,-1.58); plate('so',arc(*c,.82,0,360,72)[:-1],navyD,-.05,.04,.02); plate('sR',arc(*c,.76,0,360,72)[:-1],gold,-.05,.2,.09); face=mat('face',0x4A97F2,0x2460BE,rough=.4,coat=.2,hi=0xA9D4FF,lo=0x123F86,y=(-2.2,-1)); plate('sF',arc(*c,.62,0,360,72)[:-1],face,.1,.32,.10)
    gear=[]; n=8
    for i in range(n):
        b=360/n*i; gear+=[(c[0]+r*math.cos(math.radians(b+d)),c[1]+r*math.sin(math.radians(b+d))) for r,d in ((.285,-15),(.40,-9.5),(.40,9.5),(.285,15))]
    crm=mat('crm',0xFFF3D6,0xF3DCA8,rough=.4,y=(-2,-1.2)); plate('gear',gear,crm,.3,.46,.045,[arc(*c,.135,0,360,40)[:-1]])
    rig(0,-1.6,10.8,H); cam(0,-H/2,10.8,H)

def badge():
    gold=GOLD(); cr=mat('c',0xFFF6DC,0xFBE3AE,rough=.5,y=(-.3,.3)); plate('a',arc(0,0,.40,0,360,64)[:-1],gold,0,.2,.08); plate('b',arc(0,0,.315,0,360,64)[:-1],cr,.1,.22,.03); rig(0,0,1,1); cam(0,0,1,1)
def check():
    g=mat('g',0x7BE33A,0x35B01A,rough=.35,coat=.3,hi=0xD2FF98,lo=0x1C7A0C,y=(-.3,.35)); d=LINE(0x0E4A0A); A_,B_,C=[Vector(q) for q in ((-.33,.03),(-.11,-.20),(.33,.29))]
    def poly(r):
        u=(B_-A_).normalized(); v=(C-B_).normalized(); au=math.degrees(math.atan2(u.y,u.x)); av=math.degrees(math.atan2(v.y,v.x)); nu,nv=Vector((-u.y,u.x)),Vector((-v.y,v.x))
        k=(nv-nu).dot(v)*0; m_=(nu+nv).normalized(); inner=B_+m_*(r/m_.dot(nu))
        return arc(A_.x,A_.y,r,au+90,au+270,14)+arc(B_.x,B_.y,r,au-90,av-90,14)+arc(C.x,C.y,r,av-90,av+90,14)+[tuple(inner)]
    plate('o',poly(.165),d,-.1,0,.01); plate('c',poly(.115),g,-.05,.16,.075,(),8); rig(0,0,1,1); cam(0,0,1.1,1.1)
# ------------------------------------------------------------ ikonlar (gercek 3D, 3/4 bakis)
def mesh_from(verts,faces,m,smooth=True):
    me=bpy.data.meshes.new('m'); me.from_pydata(verts,[],faces); o=bpy.data.objects.new('m',me); S.collection.objects.link(o); me.materials.append(m); [setattr(p,'use_smooth',smooth) for p in me.polygons]; return o
def lathe(prof,m,seg=64,axis='x'):
    """(boy,yaricap) profili; koseler rounded() ile yuvarlanir"""
    v=[];f=[]
    for a,r in prof:
        for s in range(seg): t=2*math.pi*s/seg; c=(a,r*math.cos(t),r*math.sin(t)); v.append(c if axis=='x' else (c[1],a,c[2]) if axis=='y' else (c[1],c[2],a))
    for i in range(len(prof)-1):
        for s in range(seg): q=(i*seg+s,(i+1)*seg+s,(i+1)*seg+(s+1)%seg,i*seg+(s+1)%seg); f.append(q)
    o=mesh_from(v,f,m); import bmesh; b=bmesh.new(); b.from_mesh(o.data); bmesh.ops.remove_doubles(b,verts=b.verts,dist=1e-5); bmesh.ops.recalc_face_normals(b,faces=b.faces); b.to_mesh(o.data); b.free(); return o
def rounded(p,r,n=5):
    o=[p[0]]
    for i in range(1,len(p)-1):
        a,b,c=map(Vector,p[i-1:i+2]); d=min(r,(a-b).length*.48,(c-b).length*.48); u=b+(a-b).normalized()*d; w=b+(c-b).normalized()*d
        for k in range(n+1): t=k/n; o.append(tuple(u*(1-t)**2+b*2*t*(1-t)+w*t*t))
    return o+[p[-1]]
def group(objs,rot,loc=(0,0,0),sc=1.):
    e=bpy.data.objects.new('grp',None); S.collection.objects.link(e)
    for o in objs: o.parent=e
    e.rotation_euler=[math.radians(a) for a in rot]; e.location=loc; e.scale=(sc,)*3; return e
def hammer():
    gold=mat('gi',0xFFBE28,0xFF9E12,rough=.25,coat=.6,hi=0xFFE672,lo=0xB04C04,y=(-1.2,1.2),glow=.42); wood=mat('w',0xE8863A,0xB9521A,rough=.3,coat=.6,hi=0xFFB468,lo=0x742A0A,y=(-1.2,1.2)); red=mat('r',0xFF3A36,0xD3121E,rough=.2,coat=.9,hi=0xFF9A86,lo=0x7E0412,y=(-.8,.8)); dark=mat('d',0x8A3C18,0x6A2A0E,rough=.4,coat=.4,hi=0xD07840,lo=0x3E1404,y=(-1.2,0)); L=.86
    ob=[lathe(rounded([(-L,0),(-L,.52),(-.62,.56),(.62,.56),(L,.52),(L,0)],.09),wood)]
    for s in (-1,1): ob.append(lathe(rounded([(s*.50,.50),(s*.50,.66),(s*.80,.66),(s*.80,.50)],.05),gold)); ob.append(lathe(rounded([(s*.7,.3),(s*.98,.50),(s*1.06,.44),(s*1.08,0)],.08),red))
    ob.append(lathe(rounded([(-2.0,0),(-2.0,.12),(-1.9,.17),(-.4,.135),(-.4,0)],.03),wood,axis='y')); ob.append(lathe(rounded([(-2.12,0),(-2.12,.20),(-1.86,.24),(-1.80,.15)],.06),gold,axis='y'))
    for i in range(5): ob.append(lathe(rounded([(-1.74+i*.13,.14),(-1.74+i*.13,.205),(-1.63+i*.13,.205),(-1.63+i*.13,.14)],.05),dark,axis='y'))
    ob.append(lathe(rounded([(-.80,.12),(-.80,.22),(-.60,.26),(-.52,.12)],.05),gold,axis='y'))
    group(ob,(22,-32,-30),(-.08,.42,0),.92); rig(0,0,3,3); area((-2.6,4.2,5.5),1.5,95,(1,1,1),(0,0,0)); area((4,-3,2),3,60,(.55,.75,1),(0,0,0)); cam(0,0,2.6,2.6)
def cannon():
    gold=mat('gi',0xFFBE28,0xFF9E12,rough=.25,coat=.6,hi=0xFFE672,lo=0xB04C04,y=(-1.2,1.2),glow=.42); iron=mat('i',0x3C5FD0,0x22389A,rough=.2,coat=.9,hi=0xA0C0FF,lo=0x131E5E,y=(-.6,1.2)); hole=mat('h',0x0A0D1E,rough=.9,spec=0); wood=mat('w',0xE8863A,0xB9521A,rough=.3,coat=.5,hi=0xFFC98A,lo=0x742A0A,y=(-1.2,.3)); woodD=mat('wd',0xA8501E,0x84370F,rough=.4,coat=.4,hi=0xE59450,lo=0x4A1A06,y=(-1.2,0))
    ob=[lathe(rounded([(-1.16,0),(-1.16,.30),(-1.0,.50),(-.7,.54),(.55,.40),(.78,.40),(.86,.52),(1.10,.52),(1.12,.30),(.6,.27),(.6,0)],.06),iron)]
    ob+= [lathe(rounded([(a,.3),(a,b),(a+.15,b),(a+.15,.3)],.05),gold) for a,b in ((-.74,.60),(.02,.52),(.50,.47))]; ob+= [lathe(rounded([(.88,.30),(.86,.55),(1.12,.57),(1.15,.31)],.06),gold),lathe([(.62,0),(.62,.31),(1.13,.31)],hole)]
    ob+= [lathe(rounded([(-1.52,0),(-1.50,.10),(-1.40,.16),(-1.28,.12),(-1.14,.1)],.03),gold)]
    b=group(ob,(0,0,17),(.02,.24,0)); 
    car=[]
    for s in (-1,1):
        p=[(-1.12,-.78),(.78,-.78),(.86,-.52),(.62,-.30),(.42,-.02),(.08,-.02),(-.02,-.24),(-.42,-.24),(-.52,-.44),(-1.02,-.44)]; o=plate('side',p[::-1],wood,s*.50-.09,s*.50+.09,.05); car.append(o)
        for x,r in ((-.74,.30),(.46,.34)):
            w=lathe(rounded([(s*.62,0),(s*.62,r),(s*.86,r),(s*.86,0)],.05),woodD,axis='z'); t=lathe(rounded([(s*.65,r-.04),(s*.65,r+.045),(s*.83,r+.045),(s*.83,r-.04)],.04),gold,axis='z'); h=lathe(rounded([(s*.8,0),(s*.8,.12),(s*.94,.10),(s*.95,0)],.04),gold,axis='z')
            for q in (w,t,h): q.location=(x,-.80,0); car.append(q)
    c=group(car,(0,0,0)); g=group([b,c],(16,-24,3),(.05,.18,0),.93); rig(0,0,3,3); area((-2.6,4.2,5.5),1.5,95,(1,1,1),(0,0,0)); area((4,-3,2),3,60,(.55,.75,1),(0,0,0)); cam(0,0,2.8,2.8)
def bomb():
    with bpy.data.libraries.load(ROOT+'ArtSource/Specials/Bomb.blend') as (a,b): b.objects=[n for n in a.objects if n=='Bomb']
    o=b.objects[0]; S.collection.objects.link(o); mt=bpy.data.materials.new('b'); mt.use_nodes=True; n=mt.node_tree.nodes; l=mt.node_tree.links; p=n['Principled BSDF']; t=n.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(ROOT+'Assets/Art/Specials/SpecialColors.png'); t.interpolation='Closest'; l.new(t.outputs[0],p.inputs['Base Color']); p.inputs['Roughness'].default_value=.22; p.inputs['Coat Weight'].default_value=.9; p.inputs['Coat Roughness'].default_value=.08; l.new(t.outputs[0],p.inputs['Emission Color']); p.inputs['Emission Strength'].default_value=.30; o.data.materials.clear(); o.data.materials.append(mt); t.image.alpha_mode='CHANNEL_PACKED'
    e=group([o],(0,0,0)); o.rotation_euler=(math.radians(-90),0,0); e.rotation_euler=(math.radians(10),math.radians(16),math.radians(-9)); e.location=(-.05,-.32,0); rig(0,0,3,3); area((-2.6,4.2,5.5),1.5,95,(1,1,1),(0,0,0)); area((4,-3,2),3,60,(.55,.75,1),(0,0,0)); cam(0,0,3.0,3.0)
def panel():
    """pencere govdesi 8.8 x 9.4; baslik tabelasi ustte tasar"""
    gold=GOLD(); navyD=mat('nd',0x0E2F68,rough=.9,spec=0); brown=LINE(0x8A4A14); navy=mat('nv',*NAVY,rough=.6,spec=.12,hi=0x74B2FF,lo=0x0E2F68,y=(-4.5,4.2)); cream=mat('cr',*CREAM,rough=.9,spec=0,glow=.36,y=(-3,3.5)); wood=mat('wd',*WOOD,rough=.5,spec=.2,hi=0xE8955A,lo=0x481606,y=(3.4,4.8))
    plate('o',rrect(0,-.35,8.46,8.46,1.0),navyD,-.3,.0,.03); plate('r',rrect(0,-.35,8.3,8.3,.92),gold,-.2,.22,.12,[rrect(0,-.35,7.9,7.9,.74)],8); plate('n',rrect(0,-.35,8.0,8.0,.78),navy,-.2,.06,.02)
    plate('ir',rrect(0,.47,7.1,5.14,.62),gold,.0,.20,.08,[rrect(0,.47,6.86,4.90,.50)]); plate('il',rrect(0,.47,6.9,4.94,.52),brown,.0,.10,.005); plate('ic',rrect(0,.47,6.78,4.82,.46),cream,.0,.11,.008)
    def board(g):
        W2,h=3.55+g,.66+g; up=lambda u:.26*(1-(u/3.55)**2); n=40; r=.24+g*.6; Y=3.86
        top=[(u,Y+h+up(u)) for u in [W2-r-(2*(W2-r))*i/n for i in range(n+1)]]; bot=[(u,Y-h+up(u)) for u in [-(W2-r)+(2*(W2-r))*i/n for i in range(n+1)]]; e=up(W2-r)
        return arc(W2-r,Y+h-r+e,r,0,90,8)+top[1:-1]+arc(-W2+r,Y+h-r+e,r,90,180,8)+arc(-W2+r,Y-h+r+e,r,180,270,8)+bot[1:-1]+arc(W2-r,Y-h+r+e,r,270,360,8)
    plate('bo',board(.17),navyD,.1,.3,.03); plate('bg',board(.10),gold,.2,.56,.13,(),8); plate('bl',board(-.03),brown,.4,.57,.01); plate('bw',board(-.09),wood,.4,.66,.08); [ball(q*3.15,3.95,.66,.10,gold,.8) for q in (-1,1)]
    rig(0,0,9,9.8); cam(0,.2,9,10.2)
def btn():
    dk=LINE(0x0E4A0A); lipm=mat('lip',0x2E9A14,0x1F7F0C,rough=.5,hi=0x2E9A14,lo=0x14600A,y=(-1,.2)); g=mat('gr',0x86E63A,0x43BE1C,rough=.4,coat=.25,hi=0xD6FF9A,lo=0x2A9412,y=(-.7,.8))
    plate('o',rrect(0,-.04,5.06,1.92,.62),dk,-.2,.0,.03); plate('l',rrect(0,-.05,4.88,1.72,.55),lipm,-.1,.16,.06); plate('f',rrect(0,.06,4.78,1.50,.50),g,.0,.40,.20,(),10); rig(0,0,5.4,2.2); cam(0,0,5.4,2.2)
def close():
    dk=LINE(0x5A0610); r=mat('rd',0xFF5A48,0xD81E22,rough=.4,coat=.25,hi=0xFFB09A,lo=0x960A14,y=(-.4,.45)); w=mat('w',0xFFF8E4,0xF6DCAA,rough=.5,y=(-.3,.3)); gold=GOLD()
    plate('o',arc(0,0,.66,0,360,72)[:-1],dk,-.2,0,.02); plate('g',arc(0,0,.62,0,360,72)[:-1],gold,-.1,.2,.09); plate('f',arc(0,0,.50,0,360,72)[:-1],r,.05,.34,.12,(),8)
    for a in (45,-45):
        o=tube('x',[(-.235*math.cos(math.radians(a)),-.235*math.sin(math.radians(a))),(.235*math.cos(math.radians(a)),.235*math.sin(math.radians(a)))],w,.088,.36,False); o.data.use_fill_caps=True
        for q in (-1,1): ball(q*.235*math.cos(math.radians(a)),q*.235*math.sin(math.radians(a)),.36,.088,w)
    rig(0,0,1.4,1.4); cam(0,0,1.4,1.4)
def star():
    g=mat('s',0xFFC42E,0xFF9A10,rough=.25,coat=.6,hi=0xFFF2A0,lo=0xB04C04,y=(-.4,.4)); P=[]
    for i in range(10): r=.44 if i%2==0 else .235; a=math.radians(90+36*i); P.append((r*math.cos(a),r*math.sin(a)))
    def rnd(p,d,n=5):
        o=[]
        for i in range(len(p)):
            A,B_,C=[Vector(p[j%len(p)]) for j in (i-1,i,i+1)]; u=B_+(A-B_).normalized()*d; w=B_+(C-B_).normalized()*d
            for k in range(n+1): q=k/n; o.append(tuple(u*(1-q)**2+B_*2*q*(1-q)+w*q*q))
        return o
    plate('o',[(x*1.0,y*1.0) for x,y in rnd(P,.09)],LINE(0x7A3206),-.1,0,.01).scale=(1.13,1.13,1); plate('s',rnd(P,.08),g,-.05,.2,.10,(),8); rig(0,0,1,1); cam(0,0,1.1,1.1)
import time
for a in A[1:]:
    PART,SCALE=a.split(':'); SCALE=float(SCALE); OUT='r/'+PART+'.png'; T=time.time(); bpy.ops.wm.read_factory_settings(use_empty=True); S=bpy.context.scene; globals()[PART](); render(); print('DONE',PART,round(time.time()-T,1),flush=True)
