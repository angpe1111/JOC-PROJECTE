"""Reduce los triangulos de Bobina.obj (426.000 -> 14.000) sin perder sus texturas.

Uso: blender --background --python aligerar_bobina.py -- original.obj salida/Bobina.obj
"""
import bpy,sys
bpy.ops.wm.read_factory_settings(use_empty=True)
f,out=sys.argv[-2:]
bpy.ops.wm.obj_import(filepath=f)
os_=[o for o in bpy.data.objects if o.type=='MESH']; tot=0
for o in os_:
    n=sum(len(p.vertices)-2 for p in o.data.polygons); print('[b]',o.name,n,[m.name for m in o.data.materials],tuple(round(x,3) for x in o.dimensions)); tot+=n
import bmesh
for o in os_:
    bpy.context.view_layer.objects.active=o; o.select_set(True)
    bm=bmesh.new(); bm.from_mesh(o.data); n0=len(bm.verts)
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=0.0002); print('[b] vertices',n0,'->',len(bm.verts)); bm.to_mesh(o.data); bm.free()
    tot=sum(len(p.vertices)-2 for p in o.data.polygons)
    m=o.modifiers.new('d','DECIMATE'); m.ratio=min(1,14000/tot)
bpy.ops.wm.obj_export(filepath=out,export_selected_objects=True,apply_modifiers=True,export_triangulated_mesh=True,path_mode='STRIP')
dg=bpy.context.evaluated_depsgraph_get(); print('[b] queda',sum(sum(len(p.vertices)-2 for p in o.evaluated_get(dg).data.polygons) for o in os_))

from mathutils import Vector
sc=bpy.context.scene; cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam
o=os_[0]; ce=sum((o.matrix_world@Vector(c) for c in o.bound_box),Vector())/8
cam.location=ce+Vector((.3,-.55,.45)); cam.rotation_euler=(ce-cam.location).to_track_quat('-Z','Y').to_euler()
sc.render.engine='BLENDER_WORKBENCH'; sc.display.shading.color_type='TEXTURE'; sc.render.resolution_x=sc.render.resolution_y=600
sc.render.filepath=out.replace('Bobina.obj','bob.png'); bpy.ops.render.render(write_still=True)
