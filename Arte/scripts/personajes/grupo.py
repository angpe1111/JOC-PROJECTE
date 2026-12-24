# los cinco juntos. blender -b --python grupo.py -- salida.png "P:clip:frame:x:y:giro,..." ancho alto [objetivo z escala azimut]
import bpy,sys,os,math,mathutils
a=sys.argv[sys.argv.index("--")+1:]; S=os.path.dirname(os.path.abspath(__file__))+"/o/r/"; bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
for t in a[1].split(","):
    P,clip,fr,x,y,g=t.split(":"); f=S+f"{P}/{P}_anim.blend"
    with bpy.data.libraries.load(f) as (de,al): al.objects=[o for o in de.objects]; al.actions=[clip]
    rig=next(o for o in al.objects if o and o.type=="ARMATURE"); ac=al.actions[0]
    for o in al.objects:
        if o and o.type in("ARMATURE","MESH") and o.name not in sc.collection.objects: sc.collection.objects.link(o)
    if not rig.animation_data: rig.animation_data_create()
    for tr in list(rig.animation_data.nla_tracks): rig.animation_data.nla_tracks.remove(tr)
    rig.animation_data.action=ac
    try: rig.animation_data.action_slot=ac.slots[0]
    except Exception as e: print("slot",e)
    e=bpy.data.objects.new("e_"+P,None); sc.collection.objects.link(e); e.location=(float(x),float(y),0); e.rotation_euler=(0,0,math.radians(float(g))); rig.parent=e
    # cada uno en su fotograma: se cuece la pose
    f0,f1=ac.frame_range; fr=int(round(f0+(f1-f0)*float(fr[:-1])/100)) if fr.endswith('%') else int(fr); sc.frame_set(fr); bpy.context.view_layer.update(); M={b.name:b.matrix_basis.copy() for b in rig.pose.bones}; loc=rig.matrix_basis.copy(); rig.animation_data.action=None
    for b in rig.pose.bones: b.matrix_basis=M[b.name]
    rig.matrix_basis=loc
W,H=int(a[2]),int(a[3]); z=float(a[4]) if len(a)>4 else 1.0; es=float(a[5]) if len(a)>5 else 5.; az=math.radians(float(a[6])) if len(a)>6 else 0
w=bpy.data.worlds.new("w"); sc.world=w; w.color=(.50,.51,.54)
for r,en in(((50,0,30),2.6),((60,0,-60),1.0),((60,0,200),1.3)):
    l=bpy.data.lights.new("l","SUN"); l.energy=en; l.angle=.12; o=bpy.data.objects.new("l",l); o.rotation_euler=[math.radians(q) for q in r]; sc.collection.objects.link(o)
pf=[(-30,0),(1.2,0)]+[(1.2+1.6*math.sin(q*math.pi/24),1.6-1.6*math.cos(q*math.pi/24)) for q in range(1,13)]+[(2.8,14)]
me=bpy.data.meshes.new("fondo"); me.from_pydata([(x,y,z_) for x in(-40,40) for y,z_ in pf],[],[(i,i+1,i+1+len(pf),i+len(pf)) for i in range(len(pf)-1)]); s=bpy.data.objects.new("fondo",me); sc.collection.objects.link(s); me.polygons.foreach_set("use_smooth",[True]*len(me.polygons)); m=bpy.data.materials.new("suelo"); m.use_nodes=True; b=next(n for n in m.node_tree.nodes if n.type=="BSDF_PRINCIPLED"); b.inputs["Base Color"].default_value=(.030,.085,.095,1); b.inputs["Roughness"].default_value=.95; b.inputs["Specular IOR Level"].default_value=.1; s.data.materials.append(m)
c=bpy.data.objects.new("c",bpy.data.cameras.new("c")); sc.collection.objects.link(c); sc.camera=c; c.data.lens=85; d=mathutils.Vector((math.sin(az),-math.cos(az),.16)).normalized(); t=mathutils.Vector((0,0,z)); c.location=t+d*es*85/36; c.rotation_euler=(-d).to_track_quat("-Z","Y").to_euler()
for q in("BLENDER_EEVEE","BLENDER_EEVEE_NEXT"):
    try: sc.render.engine=q; break
    except TypeError: pass
sc.view_settings.view_transform="Standard"; sc.render.resolution_x=W; sc.render.resolution_y=H; sc.render.filepath=a[0]; bpy.ops.render.render(write_still=True); print("GRUPO")
