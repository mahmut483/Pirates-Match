import bpy,math,sys,bmesh
from mathutils import Vector
out=sys.argv[sys.argv.index('--')+1]; only=sys.argv[sys.argv.index('--')+2:] 
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; pi=math.pi; S=lambda a,b,x:(lambda t:t*t*(3-2*t))(min(1,max(0,(x-a)/(b-a))))
m=bpy.data.materials.new('v'); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value=.85; b.inputs['Specular IOR Level'].default_value=.1
a=nt.nodes.new('ShaderNodeVertexColor'); a.layer_name='c'; nt.links.new(a.outputs[0],b.inputs['Base Color']); nt.links.new(a.outputs[0],b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=.16
def mesh(rings,cols,close=True):
    bm=bmesh.new(); L=bm.loops.layers.color.new('c'); V=[[bm.verts.new(p) for p in r] for r in rings]; n=len(rings[0])
    for i in range(len(V)-1):
        for k in range(n):
            q=[V[i][k],V[i][(k+1)%n],V[i+1][(k+1)%n],V[i+1][k]]; f=bm.faces.new(q); f.smooth=True
            for l,(ii,kk) in zip(f.loops,((i,k),(i,(k+1)%n),(i+1,(k+1)%n),(i+1,k))): l[L]=(*cols[ii][kk],1)
    for e in(0,-1):
        f=bm.faces.new(V[e]); 
        for l in f.loops:l[L]=(*cols[e][0],1)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); me=bpy.data.meshes.new('m'); bm.to_mesh(me); bm.free(); me.materials.append(m); o=bpy.data.objects.new('o',me); sc.collection.objects.link(o); return o
WH=(.95,.96,.97);GR=(.44,.53,.64);DK=(.035,.045,.07);BK=(.95,.42,.04);UN=(.74,.80,.87)
# govde: x, z merkezi, yari genislik, yari yukseklik
prof=[(.565,-.030,.004,.004),(.545,-.024,.011,.014),(.50,-.010,.016,.022),(.455,.000,.024,.032),(.44,.004,.045,.050),(.40,.012,.066,.072),(.35,.014,.074,.079),(.29,.004,.074,.080),(.22,-.012,.090,.096),(.12,-.022,.112,.118),(0,-.020,.115,.118),(-.12,-.010,.100,.098),(-.24,.002,.074,.068),(-.33,.010,.060,.040),(-.42,.014,.085,.018),(-.52,.014,.118,.010),(-.545,.014,.110,.006)]
rs=[];cs=[]
def cat(i,t,j):
    p=[prof[max(0,min(len(prof)-1,i+d))][j] for d in(-1,0,1,2)]; return .5*(2*p[1]+(p[2]-p[0])*t+(2*p[0]-5*p[1]+4*p[2]-p[3])*t*t+(3*p[1]-p[0]-3*p[2]+p[3])*t**3)
for i in range(len(prof)-1):
    for q in range(4):
        x,z,w,h=[cat(i,q/4,j) for j in range(4)]; rs.append([Vector((x,max(.003,w)*math.cos(u),z+max(.003,h)*math.sin(u))) for u in [k/28*2*pi for k in range(28)]]); cs.append([BK if x>.447 else WH]*28)
mesh(rs,cs)
for s in(-1,1):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=.0145,location=(.395,s*.061,.034)); o=bpy.context.object; mm=bpy.data.materials.new('e'); mm.use_nodes=True; mm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.01,.01,.02,1); o.data.materials.append(mm)
def wing(s,arm,hand,sw_a,sw_h,tw):
    N=44; ARM=.40; HAND=.86; p=Vector((.10,s*.075,.045)); rings=[];cols=[]; Lt=ARM+HAND
    for i in range(N+1):
        t=i/N; d=t*Lt; k=S(ARM-.13,ARM+.15,d); el=arm+(hand-arm)*k-.10*S(.6,1,t)*1.0; sw=sw_a+(sw_h-sw_a)*k+.22*S(.65,1,t)
        dr=Vector((-math.sin(sw),s*math.cos(sw)*math.cos(el),math.cos(sw)*math.sin(el)))
        if i:p=p+dr*(Lt/N)
        ch=.27+.035*S(0,.3,t)-.05*S(.3,.55,t); ch*= (1-S(.5,1.02,t)*.93)
        ch=max(ch,.012); th=.020*(1-t)+.0035; a=tw*(1-.4*t)
        # veter yonu: govde ekseni, kanat acisina dik
        cd=Vector((1,0,0))-dr*dr.x; cd.normalize(); nn=cd.cross(dr)*s*1; nn.normalize(); cd=(cd*math.cos(a)+nn*math.sin(a))
        r=[];c=[]
        for q in range(20):
            u=q/20*2*pi; cx=(math.cos(u)+1)/2; up=math.sin(u); camber=.10*ch*math.sin(pi*cx)
            fr=.0
            if cx<.06 and t>.05: fr=-.012*(1+math.sin(i*2.1))*min(1,ch/.15)
            r.append(p+cd*((cx-.68)*ch+fr)+nn*(up*th*(.35+.65*math.sin(pi*min(1,cx+.15)))+camber))
            blk=t>.80+.05*(1-cx) ; 
            if blk: col=DK if not(.925<t<.955 and cx<.7) else (.8,.84,.88)
            elif up>=0: col=WH if cx<.16 or cx>.95 else GR
            else: col=UN if cx>.35 else WH
            c.append(col)
        rings.append(r);cols.append(c)
    return mesh(rings,cols)
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'; cam.data.ortho_scale=2.24
az=math.radians(50); el=math.radians(9); d=Vector((math.sin(az)*math.cos(el),-math.cos(az)*math.cos(el),math.sin(el))); cam.location=d*8+Vector((-.06,-.05,.05)); cam.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler()
def sun(dirv,e,c):
    l=bpy.data.lights.new('s','SUN'); l.energy=e;l.color=c;l.angle=.15; o=bpy.data.objects.new('s',l); o.rotation_euler=(-Vector(dirv)).to_track_quat('-Z','Y').to_euler(); sc.collection.objects.link(o)
sun((-.35,-.5,1),2.7,(1,.95,.85)); w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; g=w.node_tree.nodes['Background']; g.inputs[0].default_value=(.42,.62,.86,1); g.inputs[1].default_value=.62
sc.render.engine='BLENDER_EEVEE'; sc.render.resolution_x=sc.render.resolution_y=160; sc.render.film_transparent=True; sc.view_settings.view_transform='Standard'; sc.render.image_settings.color_mode='RGBA'
R=math.radians
# suzulus pozu ve cirpma: inis 0-.55, kalkis .55-1; bilek kalkista kivrilir, ucu geriden gelir
GL=(R(15),R(-9),R(-6),R(24),R(2))
def flap(ph):
    f=ph%1; f=f/.55*.5 if f<.55 else .5+(f-.55)/.45*.5; w=2*pi*f; c=math.cos(w); upst=max(0,-math.sin(w))**.8; dn=max(0,math.sin(w)); lag=math.cos(w-.75)
    arm=R(10)+R(31)*c; hand=R(2)+R(40)*lag-R(26)*upst; return (arm,hand,R(-5)-R(8)*upst,R(17)+R(34)*upst,R(-9)*dn+R(12)*upst)
def pose(k):
    if k<16: e=S(0,13,k)
    elif k<32: e=1
    else: e=1-S(35,48,k)
    F=flap(k/16+ .02); return [g+(f-g)*e for g,f in zip(GL,F)]
for k in range(48):
    if only and str(k) not in only: continue
    q=pose(k); ws=[wing(s,*q) for s in(-1,1)]; sc.render.filepath=f'{out}/b{k:02d}.png'; bpy.ops.render.render(write_still=True)
    for o in ws: bpy.data.objects.remove(o)
