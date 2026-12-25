# Kirik sayfasi 4x4: satir = renk (kirmizi, mavi, yesil, sari), sutun = dort farkli parca. blender -b -P shards.py -- 48
import os; HERE=os.path.dirname(os.path.abspath(__file__))+'/'
exec(open(HERE+'../HUD/kit.py').read().split('\nimport time\n')[0])
import random, bmesh
bpy.ops.wm.read_factory_settings(use_empty=True); S=bpy.context.scene; SCALE=1; OUT=HERE+'../../Assets/VFX/Specials/Shards.png'
COL=[(0xF01E22,0xFF6A58),(0x1670F0,0x5CB4FF),(0x2CB41C,0x8CEB4C),(0xFFAE10,0xFFE468)]
for r,(c,hi) in enumerate(COL):
    m=bpy.data.materials.new('m'); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*lin(c),1); b.inputs['Roughness'].default_value=.22; b.inputs['Coat Weight'].default_value=.6; b.inputs['Emission Color'].default_value=(*lin(c),1); b.inputs['Emission Strength'].default_value=.38
    for k in range(4):
        random.seed(40+k*7); bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1.0)
        for v in bm.verts: v.co+=Vector([random.uniform(-.17,.17) for _ in range(3)])
        dim=[(1,.86,.9),(1.12,.68,.8),(.84,.92,.8),(1.0,.74,.62)][k]
        for v in bm.verts: v.co=Vector([a*q*.60 for a,q in zip(v.co,dim)])
        # bir kose kopuk
        n=Vector([random.choice((-1,1)) for _ in range(3)]).normalized(); bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=n*.30,plane_no=n,clear_outer=True); bmesh.ops.contextual_create(bm,geom=[e for e in bm.edges if e.is_boundary])
        bmesh.ops.recalc_face_normals(bm,faces=bm.faces); me=bpy.data.meshes.new('s'); bm.to_mesh(me); o=bpy.data.objects.new('s',me); S.collection.objects.link(o); me.materials.append(m); [setattr(p,'use_smooth',True) for p in me.polygons]
        bv=o.modifiers.new('b','BEVEL'); bv.width=.045; bv.segments=3; bv.harden_normals=True; bv.limit_method='ANGLE'; bv.angle_limit=math.radians(15)
        o.rotation_euler=[random.uniform(.4,.9),random.uniform(-.8,.8),random.uniform(0,6)]; o.location=(k-1.5,1.5-r,0)
W=bpy.data.worlds.new('w'); S.world=W; W.use_nodes=True; W.node_tree.nodes['Background'].inputs[0].default_value=(.75,.82,1,1); W.node_tree.nodes['Background'].inputs[1].default_value=.45
d=bpy.data.lights.new('s','SUN'); d.energy=3.6; d.angle=.25; o=bpy.data.objects.new('s',d); S.collection.objects.link(o); o.rotation_euler=(math.radians(-38),math.radians(-28),0)
cam(0,0,4,4); S.render.resolution_x=S.render.resolution_y=512; render()
