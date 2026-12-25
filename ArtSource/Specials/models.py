# Builds the 3D special pieces: blender -b -P models.py -- outdir [Bomb RocketHalf RocketShot SuperBomb Propeller LightBall]
import bpy, bmesh, math, sys
from mathutils import Vector, noise
ARGS=sys.argv[sys.argv.index('--')+1:]; OUT=ARGS[0]; ONLY=ARGS[1:]
def want(name): return not ONLY or name in ONLY
# swatch columns in the 256px texture (top half); stripes live in the bottom half
SW=dict(ink=0,gold=1,cream=2,dark=3,rope=4,red=5,nose=6,goldd=7, orange=8,amber=9,ruby=10,sun=11,leaf=12,sea=13,pearl=14,navy=15)
def suv(n): return ((SW[n]%8+.5)/8,.875 if SW[n]<8 else .625)
def clean():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def mesh_obj(name,verts,faces,uvs,smooth=True,fuse=None):
    """uvs: swatch name or list of per-face loops uv"""
    me=bpy.data.meshes.new(name); me.from_pydata(verts,[],faces); me.update(); ob=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(ob)
    ul=me.uv_layers.new(name='UVMap'); fl=me.uv_layers.new(name='Fuse')
    for p in me.polygons:
        p.use_smooth=smooth
        for k,li in enumerate(p.loop_indices):
            ul.data[li].uv=suv(uvs) if isinstance(uvs,str) else uvs[p.index][k]
            fl.data[li].uv=(fuse[me.loops[li].vertex_index] if fuse else 0,0)
    return ob
def rounded(profile,r,n=3):
    """round every inner corner of an open (axial, radius) polyline; r may be per-corner"""
    out=[profile[0]]
    for i in range(1,len(profile)-1):
        a,b,c=Vector(profile[i-1]),Vector(profile[i]),Vector(profile[i+1]); q=r[i-1] if isinstance(r,(list,tuple)) else r
        u=(a-b); v=(c-b); d=min(q,u.length*.49,v.length*.49); p0=b+u.normalized()*d; p1=b+v.normalized()*d
        for k in range(n+1): t=k/n; out.append(tuple(p0*(1-t)**2+b*2*t*(1-t)+p1*t*t))
    out.append(profile[-1]); return out
def lathe(name,prof,sw,axis='x',seg=48,stripes=None):
    """revolve (a,r); axis x or z. stripes=(turns): use the stripe area of the texture"""
    vs=[];fs=[];uv=[]; n=len(prof)
    for a,r in prof:
        for s in range(seg):
            t=2*math.pi*s/seg; vs.append((a,r*math.cos(t),r*math.sin(t)) if axis=='x' else (r*math.cos(t),r*math.sin(t),a))
    a0,a1=prof[0][0],prof[-1][0]
    for i in range(n-1):
        for s in range(seg):
            s1=(s+1)%seg; f=(i*seg+s,(i+1)*seg+s,(i+1)*seg+s1,i*seg+s1); fs.append(f if axis=='x' else f[::-1])
            if stripes: 
                u=lambda k: k/seg*stripes; v=lambda j: .02+.5*max(0,min(1,(prof[j][0]-a0)/(a1-a0)))*.9
                q=[(u(s),v(i)),(u(s),v(i+1)),(u(s+1),v(i+1)),(u(s+1),v(i))]; uv.append(q if axis=='x' else q[::-1])
    return mesh_obj(name,vs,fs,uv if stripes else sw)
def on_ball(ob,R,lift=0.):
    """wrap a flat piece (x right, z up, y = thickness toward the viewer) onto the ball"""
    for v in ob.data.vertices:
        x,z,h=v.co.x,v.co.z,-v.co.y; d=Vector((x,0,z)); l=math.hypot(x,z); a=l/R
        q=Vector((x/l*math.sin(a) if l>1e-6 else 0,-math.cos(a),z/l*math.sin(a) if l>1e-6 else 0)); v.co=q*(R+h+lift)
def join(obs,name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active=obs[0]; bpy.ops.object.join(); o=bpy.context.object; o.name=name; o.data.name=name; return o
def remesh(ob,vox,dec=None,smooth=4):
    bpy.context.view_layer.objects.active=ob; bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
    m=ob.modifiers.new('r','REMESH'); m.mode='VOXEL'; m.voxel_size=vox; m.use_smooth_shade=True; bpy.ops.object.modifier_apply(modifier='r')
    m=ob.modifiers.new('s','SMOOTH'); m.factor=.5; m.iterations=smooth; bpy.ops.object.modifier_apply(modifier='s')
    if dec: m=ob.modifiers.new('d','DECIMATE'); m.ratio=dec; bpy.ops.object.modifier_apply(modifier='d')
    for p in ob.data.polygons: p.use_smooth=True
def paint(ob,sw):
    me=ob.data
    for l in list(me.uv_layers): me.uv_layers.remove(l)
    ul=me.uv_layers.new(name='UVMap'); me.uv_layers.new(name='Fuse')
    for d in me.uv_layers['UVMap'].data: d.uv=suv(sw)
    for d in me.uv_layers['Fuse'].data: d.uv=(0,0)
def prim(fn,**k): fn(**k); return bpy.context.object
def ball(x,z,rx,rz,ry,y=0): # ellipsoid
    o=prim(bpy.ops.mesh.primitive_uv_sphere_add,segments=18,ring_count=10,location=(x,y,z)); o.scale=(rx,ry,rz); bpy.ops.object.transform_apply(location=True,scale=True); return o
def box(x,z,w,h,t): 
    o=prim(bpy.ops.mesh.primitive_cube_add,size=1,location=(x,0,z)); o.scale=(w,t,h); bpy.ops.object.transform_apply(location=True,scale=True); return o
def skull(R,lift,s=1.,sw='cream',vox=.022,dec=.12,smooth=5):
    # flat relief: cranium + jaw, two eyes, small nose; then wrapped onto the ball
    parts=[ball(0,.10*s,.40*s,.34*s,.12),ball(-.2*s,.0,.2*s,.2*s,.115),ball(.2*s,.0,.2*s,.2*s,.115),box(0,-.25*s,.36*s,.26*s,.17)]
    for x in (-.1,.1): parts.append(ball(x*s,-.37*s,.085*s,.07*s,.088))
    sk=join(parts,'skull'); remesh(sk,vox*s,dec,smooth); paint(sk,sw); on_ball(sk,R,lift)
    eyes=[]
    for x in (-.165,.165): eyes.append(ball(x*s,.02*s,.115*s,.125*s,.05,-.105))
    eyes.append(ball(0,-.155*s,.045*s,.055*s,.045,-.09))
    e=join(eyes,'eyes'); 
    for p in e.data.polygons: p.use_smooth=True
    paint(e,'dark'); on_ball(e,R,lift); return [sk,e]
def tube(name,pts,rad,sw,seg=12,strands=3,twist=9.,amp=.16,fuse=True):
    vs=[];fs=[];fz=[]; n=len(pts); L=[0]
    for i in range(1,n): L.append(L[-1]+(Vector(pts[i])-Vector(pts[i-1])).length)
    up=Vector((0,-1,0))
    for i in range(n):
        p=Vector(pts[i]); t=(Vector(pts[min(i+1,n-1)])-Vector(pts[max(i-1,0)])).normalized(); a=t.cross(up).normalized(); b=a.cross(t).normalized()
        end=min(1,(L[-1]-L[i])/.05+.35)
        for s in range(seg):
            w=2*math.pi*s/seg; r=rad*(1-amp+amp*2*abs(math.cos(.5*strands*(w-twist*L[i]))))*(end if i>n-4 else 1); vs.append(tuple(p+a*math.cos(w)*r+b*math.sin(w)*r)); fz.append(L[i]/L[-1])
    for i in range(n-1):
        for s in range(seg): fs.append((i*seg+s,i*seg+(s+1)%seg,(i+1)*seg+(s+1)%seg,(i+1)*seg+s))
    vs.append(pts[-1]); fz.append(1.); c=len(vs)-1
    for s in range(seg): fs.append(((n-1)*seg+s,(n-1)*seg+(s+1)%seg,c))
    return mesh_obj(name,vs,fs,sw,fuse=fz)
def bez(p,n):
    out=[]
    for i in range(n+1):
        t=i/n; q=[Vector(v) for v in p]
        while len(q)>1: q=[q[k].lerp(q[k+1],t) for k in range(len(q)-1)]
        out.append(tuple(q[0]))
    return out
def fix(ob):
    bm=bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(ob.data); bm.free()
def ao(ob):
    sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=64; sc.cycles.device='CPU'
    w=bpy.data.worlds.new('w') if not bpy.data.worlds else bpy.data.worlds[0]; sc.world=w; w.light_settings.distance=.55
    m=bpy.data.materials.new('m'); ob.data.materials.clear(); ob.data.materials.append(m)
    ca=ob.data.color_attributes.new('Col','BYTE_COLOR','CORNER'); ob.data.color_attributes.active_color=ca
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active=ob
    bpy.ops.object.bake(type='AO',target='VERTEX_COLORS')
def export(ob,name):
    ob.data.materials[0].name=name
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active=ob
    bpy.ops.wm.save_as_mainfile(filepath=f'{OUT}/{name}.blend')
    bpy.ops.export_scene.fbx(filepath=f'{OUT}/{name}.fbx',use_selection=True,object_types={'MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_space_transform=True,mesh_smooth_type='FACE',colors_type='LINEAR',use_mesh_modifiers=True,add_leaf_bones=False,bake_anim=False)
    print('TRIS',name,sum(len(p.vertices)-2 for p in ob.data.polygons),'dims',tuple(round(d,3) for d in ob.dimensions))
R=1.; k=lambda z,l: (z,math.sqrt(R*R-z*z)+l)
pts=bez([(0,0,1.16),(0,0,1.36),(.03,0,1.54),(.30,0,1.55),(.46,-.02,1.68)],20)   # the fuse, shared by both bombs
nose=[]; n=16
for i in range(n+1):
    t=i/n; a=.52+.66*t; r=.765*(1-t**1.75)**.78; nose.append((a,max(r,.0005)))
tip=[(1.0,.10),(1.0,.235),(1.08,.245),(1.17,.21),(1.235,.12),(1.25,.0005)]
# ---------------------------------------------------------------- bomb (radius 1)
if want('Bomb'):
    clean(); R=1.
    arc=[(-R*math.cos(math.pi*i/22),max(1e-4,R*math.sin(math.pi*i/22))) for i in range(23)]
    parts=[lathe('ball',arc,'ink','z',40)]
    h=.17; k=lambda z,l: (z,math.sqrt(R*R-z*z)+l)
    belt=[k(-h,-.03),k(-h,.075),k(-h*.5,.095),k(0,.1),k(h*.5,.095),k(h,.075),k(h,-.03)]
    parts.append(lathe('belt',rounded(belt,[.05,.05,.05,.05,.05]),'gold','z',48))
    for side in (0,1):                                       # a buckle with the skull on both sides
        grp=[]
        q=[(.0,.60),(.0,.0)]
        ring=[]; seg=36; tr=10
        vs=[];fs=[]
        for i in range(seg):
            a=2*math.pi*i/seg
            for j in range(tr):
                b=2*math.pi*j/tr; rr=.60+.105*math.cos(b); vs.append((rr*math.cos(a),-(.06+.095*math.sin(b)),rr*math.sin(a)))
        for i in range(seg):
            for j in range(tr): fs.append((i*tr+j,((i+1)%seg)*tr+j,((i+1)%seg)*tr+(j+1)%tr,i*tr+(j+1)%tr))
        ringo=mesh_obj('ring',vs,fs,'gold'); on_ball(ringo,R); grp.append(ringo)
        vs=[(0,-.115,0)];fs=[]                               # dark dish that hides the belt inside the buckle
        for i in range(1,9):
            for s in range(seg): a=2*math.pi*s/seg; vs.append((.6*i/8*math.cos(a),-.115,.6*i/8*math.sin(a)))
        for s in range(seg): fs.append((0,1+s,1+(s+1)%seg))
        for i in range(7):
            for s in range(seg): fs.append((1+i*seg+s,1+(i+1)*seg+s,1+(i+1)*seg+(s+1)%seg,1+i*seg+(s+1)%seg))
        dish=mesh_obj('dish',vs,fs,'ink'); on_ball(dish,R); grp.append(dish)
        grp+=skull(R,.12,.98)
        if side:
            for o in grp:
                for v in o.data.vertices: v.co.x*=-1; v.co.y*=-1
        parts+=grp
    collar=[(.88,.05),(.88,.50),(1.10,.50),(1.10,.40),(1.28,.40),(1.28,.12),(1.2,.02)]
    parts.append(lathe('collar',rounded(collar,[.02,.085,.05,.08,.05]),'gold','z',30))
    pts=bez([(0,0,1.16),(0,0,1.36),(.03,0,1.54),(.30,0,1.55),(.46,-.02,1.68)],20)
    parts.append(tube('rope',pts,.105,'rope'))
    b=join(parts,'Bomb'); fix(b); ao(b); export(b,'Bomb'); print('FUSE',[(round(p[0],3),round(p[2],3)) for p in pts[::4]])
# ---------------------------------------------------------------- half a rocket, nose along +X
if want('RocketHalf'):
    clean(); parts=[]
    parts.append(lathe('body',[(-.004,.665),(.10,.672),(.2,.674),(.30,.67),(.42,.66)],'red','x',44,stripes=1))
    parts.append(lathe('cap',[(.003,.0005),(.003,.3),(.003,.655)],'dark','x',44))
    ring=[(.33,.60),(.33,.835),(.45,.865),(.57,.835),(.57,.60)]
    parts.append(lathe('ring',rounded(ring,[.065,.06,.065]),'gold','x',44))
    parts.append(lathe('nose',nose,'nose','x',44))
    tip=[(1.0,.10),(1.0,.235),(1.08,.245),(1.17,.21),(1.235,.12),(1.25,.0005)]
    parts.append(lathe('tip',rounded(tip,[.03,.05,.06,.06]),'gold','x',22))
    r=join(parts,'RocketHalf'); fix(r); ao(r); export(r,'RocketHalf')
# ---------------------------------------------------------------- the half that flies off: same nose, plus its own rear ring
if want('RocketShot'):
    clean(); parts=[]
    parts.append(lathe('body',[(-.24,.665),(-.1,.672),(.05,.674),(.25,.67),(.42,.66)],'red','x',44,stripes=1))
    parts.append(lathe('cap',[(-.30,.0005),(-.30,.3),(-.30,.64)],'dark','x',44))
    ring=[(-.33,.60),(-.33,.835),(-.21,.865),(-.09,.835),(-.09,.60)]
    parts.append(lathe('rear',rounded(ring,[.065,.06,.065]),'gold','x',44))
    ring=[(.33,.60),(.33,.835),(.45,.865),(.57,.835),(.57,.60)]
    parts.append(lathe('ring',rounded(ring,[.065,.06,.065]),'gold','x',44))
    parts.append(lathe('nose',nose,'nose','x',44))
    parts.append(lathe('tip',rounded(tip,[.03,.05,.06,.06]),'gold','x',22))
    r=join(parts,'RocketShot'); fix(r); ao(r); export(r,'RocketShot')
# ---------------------------------------------------------------- super bomb: wide dark belt, raised dark emblem with a gold skull, thick stepped collar
if want('SuperBomb'):
    clean(); arc=[(-R*math.cos(math.pi*i/36),max(1e-4,R*math.sin(math.pi*i/36))) for i in range(37)]
    parts=[lathe('ball',arc,'ink','z',64)]
    h=.215; belt=[k(-h,-.03),k(-h,.085),k(-h*.5,.105),k(0,.11),k(h*.5,.105),k(h,.085),k(h,-.03)]
    parts.append(lathe('belt',rounded(belt,[.06,.05,.05,.05,.06],4),'dark','z',72))
    for side in (0,1):
        seg=56; prof=[(.12,.165),(.25,.165),(.38,.165),(.50,.165),(.58,.163),(.635,.152),(.67,.13),(.69,.10),(.697,.06),(.70,-.04)]
        vs=[(0,-.165,0)]; fs=[(0,1+s,1+(s+1)%seg) for s in range(seg)]
        for r_,t_ in prof:
            for s in range(seg): a=2*math.pi*s/seg; vs.append((r_*math.cos(a),-t_,r_*math.sin(a)))
        for i in range(len(prof)-1):
            for s in range(seg): fs.append((1+i*seg+s,1+(i+1)*seg+s,1+(i+1)*seg+(s+1)%seg,1+i*seg+(s+1)%seg))
        disc=mesh_obj('disc',vs,fs,'dark'); on_ball(disc,R); grp=[disc]+skull(R,.165,1.12,'gold',.014,.22,14)
        if side:
            for o in grp:
                for v in o.data.vertices: v.co.x*=-1; v.co.y*=-1
        parts+=grp
    collar=[(.74,.05),(.74,.68),(1.03,.68),(1.03,.47),(1.29,.47),(1.29,.17),(1.19,.02)]
    parts.append(lathe('collar',rounded(collar,[.03,.12,.03,.10,.07],5),'gold','z',44))
    parts.append(tube('rope',pts,.15,'rope',14))
    b=join(parts,'SuperBomb'); fix(b); ao(b); export(b,'SuperBomb')
# ---------------------------------------------------------------- propeller: a ship's screw, faces the viewer (-y), turns around y
def facing(ob):                                          # lathe around z -> around the view axis
    for v in ob.data.vertices: v.co=Vector((v.co.x,-v.co.z,v.co.y))
    return ob
def disc(name,at,rings,sw,seg=40):
    """closed dome over a unit disc; at(a,b,f)->point; rings=[f...] from rim to centre; sw(f)->swatch"""
    vs=[];fs=[];sws=[]
    for f in rings:
        for s in range(seg): w=2*math.pi*s/seg; vs.append(at(f*math.cos(w),f*math.sin(w),f))
    for i in range(len(rings)-1):
        for s in range(seg): fs.append((i*seg+s,i*seg+(s+1)%seg,(i+1)*seg+(s+1)%seg,(i+1)*seg+s)); sws.append(sw((rings[i]+rings[i+1])/2))
    vs.append(at(0,0,0)); c=len(vs)-1; l=(len(rings)-1)*seg
    for s in range(seg): fs.append((l+s,l+(s+1)%seg,c)); sws.append(sw(0))
    return mesh_obj(name,vs,fs,[[suv(q)]*len(f) for q,f in zip(sws,fs)])
def star(R,lift,long,short,sw='gold',h=.09,points=4):    # faceted compass star, wrapped onto a ball
    vs=[(0,-h,0)]; n=points*2
    for i in range(n): w=math.pi/2+2*math.pi*i/n; r=long if i%2==0 else short; vs.append((r*math.cos(w),-.012,r*math.sin(w)))
    for i in range(n): w=math.pi/2+2*math.pi*i/n; r=long if i%2==0 else short; vs.append((r*math.cos(w)*1.04,.05,r*math.sin(w)*1.04))
    fs=[(0,1+(i+1)%n,1+i) for i in range(n)]+[(1+i,1+(i+1)%n,1+n+(i+1)%n,1+n+i) for i in range(n)]
    o=mesh_obj('star',vs,fs,sw,smooth=False); on_ball(o,R,lift); return o
if want('Propeller'):
    clean(); parts=[]
    def interp(x,xs,ys):
        for i in range(len(xs)-1):
            if x<=xs[i+1]: return ys[i]+(ys[i+1]-ys[i])*(x-xs[i])/(xs[i+1]-xs[i])
        return ys[-1]
    def blade_at(th0,front):
        def at(a,b,f,lift=0.):
            s=(a+1)/2; r=.20+s*1.05; th=th0-.62*s**1.35; side=b*.66*(.84+.24*a-.18*a*a)
            h=interp(f,[0,.74,.80,.86,.93,.985,1],[.165,.115,.105,.15,.165,.09,.0]) if front else interp(f,[0,.9,1],[.08,.06,.0])
            h+=lift; pitch=(.50-.20*s)*side                    # twisted like a real screw
            c,sn=math.cos(th),math.sin(th); return (r*c-side*sn, -(h if front else -h)+pitch, r*sn+side*c)
        return at
    for i in range(3):
        th=math.pi/2+2*math.pi*i/3; at=blade_at(th,True)
        parts.append(disc('front',at,[1,.985,.955,.93,.895,.86,.83,.80,.74,.6,.42,.22],lambda f:'gold' if f>.81 else 'orange',52))
        parts.append(disc('back',blade_at(th,False),[1,.9,.5],lambda f:'amber',52))
        hh=lambda f: interp(f,[0,.7,.9,1],[.030,.026,.012,-.03])
        parts.append(disc('inlay',lambda a,b,f,at=at:(lambda A,B: at(A,B,min(.74,math.hypot(A,B)),hh(f)))(.22+.42*a,.30+.19*b*(1-.25*a)),[1,.9,.7,.4],lambda f:'cream',30))
    parts.append(facing(lathe('collar',rounded([(-.16,.28),(-.16,.47),(.17,.50),(.30,.45),(.30,.33)],[.08,.09,.09,.06],4),'gold','z',44)))
    D=.45; dome=[(D*math.cos(math.pi/2*(1-i/12))*1.0+.03,max(5e-4,D*math.sin(math.pi/2*(1-i/12))*.93)) for i in range(13)]
    parts.append(facing(lathe('dome',dome,'navy','z',44)))
    st=star(D,.0,.34,.115,'sun',.08); 
    for v in st.data.vertices: v.co=Vector((v.co.x*.94,v.co.y-.035,v.co.z*.94))
    parts.append(st)
    p=join(parts,'Propeller'); fix(p); ao(p); export(p,'Propeller')
# ---------------------------------------------------------------- light ball: gem coloured glass between twisted gold ribs, compass caps on the poles
if want('LightBall'):
    clean(); parts=[]; seg=8; sub=6; rows=26; twist=1.15
    cols=['ruby','sun','leaf','sea']; vs=[];fs=[];uv=[]
    ang=lambda i,j: 2*math.pi*(j/(seg*sub))+twist*math.sin((i/rows-.5)*math.pi)
    for i in range(rows+1):
        lat=math.pi*(i/rows-.5)*.94
        for j in range(seg*sub):
            q=abs(2*((j%sub)/sub)-1); bulge=1.0+.045*(1-q*q); w=ang(i,j); vs.append((bulge*math.cos(lat)*math.cos(w),bulge*math.cos(lat)*math.sin(w),bulge*math.sin(lat)))
    n=seg*sub
    for i in range(rows):
        for j in range(n): fs.append((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j)); uv.append([suv(cols[(j//sub)%4])]*4)
    parts.append(mesh_obj('glass',vs,fs,uv))
    for g in range(seg):
        line=[]
        for i in range(rows+1):
            lat=math.pi*(i/rows-.5)*.94; w=ang(i,g*sub); line.append((1.015*math.cos(lat)*math.cos(w),1.015*math.cos(lat)*math.sin(w),1.015*math.sin(lat)))
        parts.append(tube('rib',line,.062,'gold',8,0,0,0,False))
    for s in (1,-1):
        cap=lathe('cap',rounded([(.84,.54),(.92,.53),(1.04,.44),(1.115,.24),(1.13,.0005)],[.03,.04,.05]),'gold','z',36)
        st=star(1.12,.035,.34,.13,'navy',.05)
        for v in st.data.vertices: v.co=Vector((v.co.x,v.co.z,-v.co.y))
        for o in (cap,st):
            if s<0:
                for v in o.data.vertices: v.co=Vector((v.co.x,-v.co.y,-v.co.z))
            parts.append(o)
    b=join(parts,'LightBall'); fix(b); ao(b); export(b,'LightBall')
