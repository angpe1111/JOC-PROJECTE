import bpy,sys,math
from mathutils import Vector
a=sys.argv[sys.argv.index("--")+1:]
bpy.ops.wm.open_mainfile(filepath=a[0]); sc=bpy.context.scene
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE'); ac=bpy.data.actions["Quieto"]; rig.animation_data.action=ac
try: rig.animation_data.action_slot=ac.slots[0]
except Exception: pass
sc.frame_set(int(ac.frame_range[0]))
for r,e in(((55,0,-25),3.2),((60,0,70),1.4),((60,0,190),2)):
    l=bpy.data.objects.new("l",bpy.data.lights.new("l",'SUN')); l.data.energy=e; l.rotation_euler=[math.radians(x) for x in r]; sc.collection.objects.link(l)
c=bpy.data.objects.new("c",bpy.data.cameras.new("c")); sc.collection.objects.link(c); sc.camera=c; c.data.lens=70
if not sc.world: sc.world=bpy.data.worlds.new("w")
sc.world.color=(.55,.55,.6); sc.view_settings.view_transform='Standard'; sc.render.film_transparent=True
sc.render.resolution_x=sc.render.resolution_y=512; sc.render.image_settings.color_mode='RGBA'
d=Vector((-.42,-1,.06)).normalized(); t=Vector((0,-.05,1.62)); c.location=t+d*2.45; c.rotation_euler=(-d).to_track_quat("-Z","Y").to_euler()
sc.render.filepath=a[1]; bpy.ops.render.render(write_still=True)
