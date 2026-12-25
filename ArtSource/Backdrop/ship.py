import bpy,math,sys,bmesh
from mathutils import Vector
out=sys.argv[sys.argv.index('--')+1]; bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; pi=math.pi
def mat(c,r=.8,e=.08):
    m=bpy.data.materials.new('m'); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=r; b.inputs['Emission Color'].default_value=(*c,1); b.inputs['Emission Strength'].default_value=e; return m
HU=mat((.20,.085,.04)); HL=mat((.42,.20,.08)); GO=mat((.75,.42,.09)); SA=mat((.90,.80,.62),.9,.12); WO=mat((.16,.08,.045)); FL=mat((.62,.05,.04)); RO=mat((.12,.08,.06)); WN=mat((.06,.05,.05))
def grid(P,m,smooth=True,solid=0):
    v=[p for r in P for p in r]; n=len(P[0]); f=[(i*n+k,i*n+k+1,(i+1)*n+k+1,(i+1)*n+k) for i in range(len(P)-1) for k in range(n-1)]
    me=bpy.data.meshes.new('g'); me.from_pydata(v,[],f); me.materials.append(m); o=bpy.data.objects.new('g',me); sc.collection.objects.link(o)
    for p in me.polygons:p.use_smooth=smooth
    if solid: k=o.modifiers.new('s','SOLIDIFY'); k.thickness=solid
    return o
def rod(a,b,r1,r2,m):
    a=Vector(a);b=Vector(b); bpy.ops.mesh.primitive_cone_add(vertices=10,radius1=r1,radius2=r2,depth=(b-a).length,location=(a+b)/2); o=bpy.context.object; o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler(); o.data.materials.append(m); return o
S=lambda a,b,x:(lambda t:t*t*(3-2*t))(min(1,max(0,(x-a)/(b-a))))
# govde: x -2.2 (kic) .. 2.2 (bas)
def sheer(x): return .62+.10*x*x*.45+.42*S(-1.0,-1.25,x)+.30*S(-1.7,-1.8,x)+.26*S(1.35,1.6,x)
def beam(x): return .60*(1-max(0,(x-.4)/1.95)**2.4)*(1-.28*S(-1.0,-2.3,x))
N=70;M=16
for s in(-1,1):
    P=[]
    for i in range(N+1):
        x=-2.2+4.5*i/N; B=max(.012,beam(x)); top=sheer(x); r=[]
        for k in range(M+1):
            t=k/M; z=-.35+(top+.35)*t; w=B*(math.sin(min(1,t*1.55+.12)*pi/2)**.7)*(1-.16*S(.55,1,t)); r.append(Vector((x+.16*S(.8,2.3,x)*t+(-.18*S(-1.4,-2.2,x))*t,s*w,z)))
        P.append(r)
    grid(P,HU)
    for z0,h,m in((.36,.05,GO),(.60,.035,HL),(.14,.06,HL)):   # kusaklar
        Q=[[p+Vector((0,s*.018,0)) for p in (r[0].lerp(r[-1],(z0+.35)/(r[-1].z+.35)),r[0].lerp(r[-1],(z0+h+.35)/(r[-1].z+.35)))] for r in P]
        for q,r in zip(Q,P):
            for p in q:
                t=(p.z+.35)/(r[-1].z+.35)*M; k=min(M-1,int(t)); e=r[k].lerp(r[k+1],t-k); p.x=e.x;p.y=e.y+s*.02
        grid(Q,m)
    R0=[[r[-1]+Vector((0,s*.02,-.03)),r[-1]+Vector((0,s*.02,.05))] for r in P]; grid(R0,GO if s else HL,True,.04)
    for x in[-1.35+.42*i for i in range(6)]:   # top kapaklari
        r=P[round((x+2.2)/4.5*N)]; t=(.475+.35)/(r[-1].z+.35)*M; k=int(t); e=r[k].lerp(r[k+1],t-k); bpy.ops.mesh.primitive_cube_add(location=(e.x,e.y,.475),size=1); o=bpy.context.object; o.scale=(.13,.05,.10); o.data.materials.append(WN)
D=[[Vector((x,-beam(x)*.8,sheer(x)-.10)),Vector((x,beam(x)*.8,sheer(x)-.10))] for x in[-2.2+4.4*i/60 for i in range(61)]]; grid(D,HL,False)
bpy.ops.mesh.primitive_cube_add(location=(-2.32,0,.95),size=1); o=bpy.context.object; o.scale=(.07,.72,.75); o.data.materials.append(HL)
rod((2.1,0,.95),(3.25,0,1.45),.05,.02,WO)
def sail(x,z0,z1,w0,w1,b):   # b: ruzgar gobegi (+x)
    P=[]
    for i in range(13):
        t=i/12; r=[]
        for k in range(17):
            u=k/16*2-1; z=z1+(z0-z1)*t+.07*(1-u*u)*S(.6,1,t); w=w1+(w0-w1)*t; r.append(Vector((x+.06+b*(1-u*u*.85)*math.sin(pi*(.12+.80*t))**.8,u*w,z)))
        P.append(r)
    o=grid(P,SA,True,.015); rod((x+.05,-w1*1.08,z1+.02),(x+.05,w1*1.08,z1+.02),.025,.025,WO); return o
for x,H,sc_ in((-1.35,2.85,.74),(0,3.75,1),(1.25,3.2,.86)):
    rod((x,0,.4),(x,0,H+.15),.055,.02,WO); b0=1.02 if x>-1 else 1.55; h=H-b0; w=.98*sc_
    sail(x,b0,b0+h*.42,w,w*.86,.36*sc_); sail(x,b0+h*.47,b0+h*.76,w*.82,w*.62,.28*sc_); sail(x,b0+h*.80,b0+h*.98,w*.58,w*.42,.17*sc_)
    F=[[Vector((x-.02-.62*sc_*i/12,.05*math.sin(i*.9),H+.12+.03*math.sin(i*.8)-.0*i)),Vector((x-.02-.62*sc_*i/12,.05*math.sin(i*.9),H+.34-.06*i/12+.03*math.sin(i*.8)))] for i in range(13)]; grid(F,FL)
def tri(a,b,c):
    a,b,c=map(Vector,(a,b,c)); P=[]
    for i in range(9):
        t=i/8; l=a.lerp(b,t); r=a.lerp(c,t); P.append([l.lerp(r,k/8)+Vector((0,.16*math.sin(pi*k/8)*t,0)) for k in range(9)])
    grid(P,SA,True,.01)
tri((1.35,0,3.0),(3.1,0,1.45),(1.75,0,1.25)); tri((.1,0,2.0),(1.05,0,1.1),(.2,0,1.0))
for a,b in(((1.25,0,3.25),(3.2,0,1.43)),((0,0,3.7),(1.25,0,2.6)),((-1.35,0,2.8),(0,0,2.2)),((-1.35,0,2.8),(-2.3,0,1.4))): rod(a,b,.012,.012,RO)
for x,H in((-1.35,2.2),(0,2.7),(1.25,2.35)):
    for d in(-.28,-.14,0,.14):
        for s in(-1,1): rod((x+d-.1,s*beam(x)*.92,sheer(x)),(x,s*.03,H),.009,.007,RO)
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'; cam.data.ortho_scale=5.9
def look(az,el):
    az,el=map(math.radians,(az,el)); d=Vector((math.sin(az)*math.cos(el),-math.cos(az)*math.cos(el),math.sin(el))); cam.location=d*20+Vector((.35,0,1.95)); cam.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler()
l=bpy.data.lights.new('s','SUN'); l.energy=3.3;l.color=(1,.93,.80);l.angle=.05; o=bpy.data.objects.new('s',l); o.rotation_euler=(-Vector((.75,-.75,.85))).to_track_quat('-Z','Y').to_euler(); sc.collection.objects.link(o)
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; g=w.node_tree.nodes['Background']; g.inputs[0].default_value=(.40,.60,.88,1); g.inputs[1].default_value=.75
sc.render.engine='BLENDER_EEVEE'; sc.render.resolution_x=sc.render.resolution_y=512; sc.render.film_transparent=True; sc.view_settings.view_transform='Standard'; sc.render.image_settings.color_mode='RGBA'
for n,az in(('ShipA',34),('ShipB',62)):
    look(az,3); sc.render.filepath=f'{out}/{n}.png'; bpy.ops.render.render(write_still=True)
