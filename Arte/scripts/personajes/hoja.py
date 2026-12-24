# hoja de contactos de animaciones, con textura. blender --background P_anim.blend --python hoja.py -- salida [clips] [fotogramas] [lado|frente]
import bpy,sys,os,math; from mathutils import Vector
a=sys.argv[sys.argv.index("--")+1:]; out=a[0]; os.makedirs(out,exist_ok=True); sc=bpy.context.scene; rig=next(o for o in bpy.data.objects if o.type=='ARMATURE'); rig.data.pose_position='POSE'
B=a[1].split(",") if len(a)>1 and a[1] else [x.name for x in bpy.data.actions]; K=int(a[2]) if len(a)>2 else 6; vista=a[3] if len(a)>3 else "34"
for o in list(bpy.data.objects):
    if o.type in('LIGHT','CAMERA'): bpy.data.objects.remove(o)
sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='TEXTURE'; sh.show_shadows=True; sh.show_cavity=True; sc.view_settings.view_transform='Standard'; bpy.ops.mesh.primitive_plane_add(size=8,location=(0,0,0))
c=bpy.data.objects.new("c",bpy.data.cameras.new("c")); sc.collection.objects.link(c); sc.camera=c; c.data.type='ORTHO'; c.data.ortho_scale=2.7; sc.render.resolution_x=sc.render.resolution_y=int(a[4]) if len(a)>4 else 250
d=Vector({"34":(.55,-1,.18),"frente":(0,-1,.05),"lado":(1,-.05,.05),"atras":(-.5,1,.2)}[vista]).normalized(); c.location=Vector((0,0,1.02))+d*8; c.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler()
for bi,n in enumerate(B):
    ac=bpy.data.actions.get(n)
    if not ac: print("FALTA",n); continue
    rig.animation_data.action=ac
    try: rig.animation_data.action_slot=ac.slots[0]
    except Exception: pass
    f0,f1=ac.frame_range
    for k in range(K): sc.frame_set(int(round(f0+(f1-f0)*(k+.35)/K))); sc.render.filepath=os.path.join(out,f"{bi:02d}_{k:02d}.png"); bpy.ops.render.render(write_still=True)
print("HOJA",len(B))
