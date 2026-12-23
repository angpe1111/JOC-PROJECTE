# Aligera piezas pequeñas (RAM, Fuente, Ventilador, SSD) sin cambiar tamaño, materiales ni texturas.
# Uso: blender --background --python aligerar_piezas.py -- entrada.fbx salida.fbx triangulos
import bpy, sys
ent, sal, meta = sys.argv[sys.argv.index('--') + 1:][:3]
meta = int(meta)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=ent)
mallas = [o for o in bpy.data.objects if o.type == 'MESH']
def tris():
    return sum(len(p.vertices) - 2 for o in mallas for p in o.data.polygons)
def caja():
    ps = [o.matrix_world @ v.co for o in mallas for v in o.data.vertices]
    return [round(max(p[i] for p in ps) - min(p[i] for p in ps), 4) for i in range(3)]
antes, c0 = tris(), caja()
print('ANTES', antes, c0, [(o.name, len(o.data.materials), tuple(round(s, 3) for s in o.scale)) for o in mallas])
for o in mallas:
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    w = o.modifiers.new('soldar', 'WELD'); w.merge_threshold = max(o.dimensions) / max(o.scale) * 0.0005
    bpy.ops.object.modifier_apply(modifier='soldar')
f = meta / max(1, tris())
for o in mallas:
    n = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if f < 1 and n > 60:
        d = o.modifiers.new('aligerar', 'DECIMATE'); d.ratio = max(f, 40 / n)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier='aligerar')
# aristas vivas otra vez (soldar y aligerar las redondea)
for o in mallas:
    bpy.context.view_layer.objects.active = o
    if o.data.has_custom_normals:
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
    o.data.shade_smooth()
    o.data.set_sharp_from_angle(angle=0.6)
print('DESPUES', tris(), caja())
bpy.ops.export_scene.fbx(filepath=sal, use_selection=False, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False, path_mode='AUTO', embed_textures=False, bake_anim=False)
