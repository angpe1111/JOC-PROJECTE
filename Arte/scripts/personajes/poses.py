# poses sueltas en grande. blender --background P_anim.blend --python poses.py -- prefijo "clip:fotograma:azimut:z:escala,..." [px]
import bpy,sys,os,math; from mathutils import Vector
a=sys.argv[sys.argv.index("--")+1:]; sc=bpy.context.scene; rig=next(o for o in bpy.data.objects if o.type=='ARMATURE'); rig.data.pose_position='POSE'
for o in list(bpy.data.objects):
    if o.type in('LIGHT','CAMERA'): bpy.data.objects.remove(o)
sc.render.engine='BLENDER_WORKBENCH'; sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='TEXTURE'; sh.show_shadows=False; sh.show_cavity=True; sh.show_backface_culling=True; sc.view_settings.view_transform='Standard'; bpy.ops.mesh.primitive_plane_add(size=8,location=(0,0,0))
c=bpy.data.objects.new("c",bpy.data.cameras.new("c")); sc.collection.objects.link(c); sc.camera=c; c.data.type='ORTHO'; sc.render.resolution_x=sc.render.resolution_y=int(a[2]) if len(a)>2 else 480
for k,q in enumerate(a[1].split(",")):
    n,f,az,z,s=q.split(":"); ac=bpy.data.actions[n]; rig.animation_data.action=ac
    try: rig.animation_data.action_slot=ac.slots[0]
    except Exception: pass
    sc.frame_set(int(f)); r=math.radians(float(az)); d=Vector((math.sin(r),-math.cos(r),.12)).normalized(); c.data.ortho_scale=float(s); hp=rig.matrix_world@rig.pose.bones["mixamorig:Hips"].head; c.location=Vector((hp.x,hp.y,float(z)))+d*8; c.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler(); sc.render.filepath=f"{a[0]}_{k:02d}.png"; bpy.ops.render.render(write_still=True)
