"""Prepara a Albert para el juego a partir del modelo generado (albert_final.glb):
limpia y pule la malla, la optimiza, reduce las texturas, crea el esqueleto (nombres de Mixamo, con dedos)
y calcula los pesos. Uso: blender --background --python rig_albert.py -- <entrada.glb> <salida.blend>"""
import bpy, bmesh, sys, math
import numpy as np
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
ENTRADA = args[0] if args else r"C:\Users\angel\Downloads\albert_final.glb"
SALIDA = args[1] if len(args) > 1 else r"C:\Users\angel\JUEGO\Arte\Personajes\Albert\Albert.blend"
CARAS_OBJETIVO = 15000

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=ENTRADA)
obj = [o for o in bpy.data.objects if o.type == 'MESH'][0]
for o in list(bpy.data.objects):
    if o.type == 'EMPTY':
        for c in o.children:
            mw = c.matrix_world.copy(); c.parent = None; c.matrix_world = mw
        bpy.data.objects.remove(o)
bpy.context.view_layer.objects.active = obj; obj.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
obj.name = "Albert"; obj.data.name = "Albert"
me = obj.data
zmin = min(v.co.z for v in me.vertices)
for v in me.vertices: v.co.z -= zmin          # pies en el suelo
print("ORIGINAL", len(me.vertices), "vértices", len(me.polygons), "caras")

# ---------------------------------------------------------------- limpieza
bm = bmesh.new(); bm.from_mesh(me)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
# trocitos sueltos (restos del generador)
bm.verts.ensure_lookup_table()
visto = set(); quitar = []
for v in bm.verts:
    if v in visto: continue
    isla = []; pila = [v]; visto.add(v)
    while pila:
        a = pila.pop(); isla.append(a)
        for e in a.link_edges:
            b = e.other_vert(a)
            if b not in visto: visto.add(b); pila.append(b)
    if len(isla) < 30: quitar += isla
bmesh.ops.delete(bm, geom=quitar, context='VERTS')
print("TROZOS_SUELTOS", len(quitar))

# pelo: suavizar los pinchos (se detecta por el color oscuro de la textura y la altura)
img = [n.image for n in me.materials[0].node_tree.nodes if n.type == 'TEX_IMAGE' and any(l.to_socket.name == 'Base Color' for l in n.outputs[0].links)][0]
w, h = img.size; px = np.empty(w * h * 4, dtype=np.float32); img.pixels.foreach_get(px); px = px.reshape(h, w, 4)
uv = bm.loops.layers.uv.active
def lum(l):
    u, v = l[uv].uv; x = min(w - 1, max(0, int(u % 1 * w))); y = min(h - 1, max(0, int(v % 1 * h)))
    c = px[y, x]; return 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]
pelo = [v for v in bm.verts if v.co.z > 1.70 and v.link_loops and sum(lum(l) for l in v.link_loops) / len(v.link_loops) < 0.20]
for _ in range(8):
    bmesh.ops.smooth_vert(bm, verts=pelo, factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
print("PELO_SUAVIZADO", len(pelo))
bm.to_mesh(me); bm.free()

# ---------------------------------------------------------------- optimizar
mod = obj.modifiers.new("Reducir", 'DECIMATE'); mod.decimate_type = 'COLLAPSE'
mod.ratio = min(1.0, CARAS_OBJETIVO / len(me.polygons)); mod.use_collapse_triangulate = True
bpy.ops.object.modifier_apply(modifier=mod.name)
bpy.ops.object.shade_smooth()
# sombreado suave pero respetando bordes muy marcados
try: bpy.ops.object.shade_smooth_by_angle(angle=math.radians(60))
except Exception: pass
print("OPTIMIZADO", len(me.vertices), "vértices", len(me.polygons), "caras")

# texturas: 1024 la de color y 512 la de metal/rugosidad (sobra para un personaje de juego)
mat = me.materials[0]
for n in mat.node_tree.nodes:
    if n.type == 'TEX_IMAGE' and n.image:
        es_color = any(l.to_socket.name == 'Base Color' for l in n.outputs[0].links)
        n.image.name = "Albert_Color" if es_color else "Albert_MetalRugosidad"
        lado = 1024 if es_color else 512
        if n.image.size[0] > lado: n.image.scale(lado, lado)
bpy.ops.file.pack_all()

# ---------------------------------------------------------------- esqueleto
P = "mixamorig:"
def lado(s):
    L = "Left" if s > 0 else "Right"
    xl = 0.12 if s > 0 else -0.14
    xf = 0.17 if s > 0 else -0.20
    X = lambda x: s * x
    hs = [
        (L+"Shoulder", "Spine2", (X(0.05), 0.04, 1.44), (X(0.21), 0.06, 1.43)),
        (L+"Arm", L+"Shoulder", (X(0.21), 0.06, 1.43), (X(0.29), 0.09, 1.12)),
        (L+"ForeArm", L+"Arm", (X(0.29), 0.09, 1.12), (X(0.325), 0.03, 0.86)),
        (L+"Hand", L+"ForeArm", (X(0.325), 0.03, 0.86), (X(0.33), 0.0, 0.70)),
        # pulgar: sale de la base de la mano por delante y por dentro y se cierra sobre el índice
        (L+"HandThumb1", L+"Hand", (X(0.285), -0.02, 0.83), (X(0.265), -0.065, 0.775)),
        (L+"HandThumb2", L+"HandThumb1", (X(0.265), -0.065, 0.775), (X(0.26), -0.08, 0.725)),
        (L+"HandThumb3", L+"HandThumb2", (X(0.26), -0.08, 0.725), (X(0.265), -0.075, 0.69)),
        (L+"UpLeg", "Hips", (xl, 0.04, 0.70), (xl, 0.05, 0.40)),
        (L+"Leg", L+"UpLeg", (xl, 0.05, 0.40), (xl + 0.01, 0.07, 0.12)),
        (L+"Foot", L+"Leg", (xl + 0.01, 0.07, 0.12), (xf, -0.12, 0.04)),
        (L+"ToeBase", L+"Foot", (xf, -0.12, 0.04), (xf, -0.23, 0.03)),
    ]
    # dedos en puño: nudillo abajo por fuera, falange 1 baja, la 2 entra hacia la palma y la 3 sube
    for nombre, y in (("Index", -0.05), ("Middle", -0.018), ("Ring", 0.014), ("Pinky", 0.042)):
        corto = 0.85 if nombre == "Pinky" else 1.0
        k = (X(0.325), y, 0.695); m1 = (X(0.305), y, 0.655 + 0.01 * (1 - corto))
        m2 = (X(0.272), y, 0.66); m3 = (X(0.262), y, 0.70)
        hs += [(L+"Hand"+nombre+"1", L+"Hand", k, m1), (L+"Hand"+nombre+"2", L+"Hand"+nombre+"1", m1, m2),
               (L+"Hand"+nombre+"3", L+"Hand"+nombre+"2", m2, m3)]
    return hs

huesos = [
    ("Hips", None, (0, 0.03, 0.66), (0, 0.03, 0.78)),
    ("Spine", "Hips", (0, 0.03, 0.78), (0, 0.03, 0.92)),
    ("Spine1", "Spine", (0, 0.03, 0.92), (0, 0.03, 1.08)),
    ("Spine2", "Spine1", (0, 0.03, 1.08), (0, 0.04, 1.47)),
    ("Neck", "Spine2", (0, 0.04, 1.47), (0, 0.03, 1.57)),
    ("Head", "Neck", (0, 0.03, 1.57), (0, 0.02, 1.80)),
    ("HeadTop_End", "Head", (0, 0.02, 1.80), (0, 0.02, 1.98)),
] + lado(1) + lado(-1)

arm = bpy.data.armatures.new("Albert_Rig")
rig = bpy.data.objects.new("Albert_Rig", arm)
bpy.context.scene.collection.objects.link(rig)
bpy.ops.object.select_all(action='DESELECT')
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode='EDIT')
for n, p, hd, tl in huesos:
    b = arm.edit_bones.new(P + n); b.head = hd; b.tail = tl; b.roll = 0
for n, p, hd, tl in huesos:
    if p:
        b = arm.edit_bones[P + n]; b.parent = arm.edit_bones[P + p]
        b.use_connect = (Vector(b.parent.tail) - Vector(b.head)).length < 1e-4 and not any(k in n for k in ("Shoulder", "UpLeg", "1"))
# eje de giro de los dedos: que el eje X local sea el de cerrar el puño (perpendicular a la fila de nudillos)
for b in arm.edit_bones:
    if any(k in b.name for k in ("Index", "Middle", "Ring", "Pinky", "Thumb")):
        b.align_roll(Vector((1 if b.name.startswith(P + "Left") else -1, 0, 0)))   # eje X local = cerrar/abrir
arm.edit_bones[P + "HeadTop_End"].use_deform = False
bpy.ops.object.mode_set(mode='OBJECT')

# ---------------------------------------------------------------- pesos
obj.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.object.parent_set(type='ARMATURE_AUTO')

# Las manos son un puño cerrado (dedos pegados): el calor reparte mal entre dedos tan juntos.
# Se rehacen los pesos de la mano por cercanía a cada falange, suavizados, solo en la zona de la mano.
def dist_seg(p, a, b):
    ab = b - a; t = max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared)); return (p - (a + ab * t)).length
vg = {g.name: g for g in obj.vertex_groups}
for L, s in (("Left", 1), ("Right", -1)):
    mano = [b for b in rig.data.bones if b.name.startswith(P + L + "Hand")]
    muneca = rig.data.bones[P + L + "Hand"].head_local
    eje = (rig.data.bones[P + L + "Hand"].tail_local - muneca).normalized()
    brazo = {obj.vertex_groups[P + L + n].index for n in ("ForeArm", "Hand")} | {g.index for g in obj.vertex_groups if g.name.startswith(P + L + "Hand")}
    for v in me.vertices:
        p = v.co
        if s * p.x < 0.20 or p.z > 0.95: continue
        # solo vértices que el cálculo automático ya puso sobre todo en el brazo (no la pierna ni el pantalón)
        if sum(g.weight for g in v.groups if g.group in brazo) < 0.6: continue
        f = (p - muneca).dot(eje)
        if f < -0.02: continue                        # por encima de la muñeca: no se toca
        mezcla = min(1.0, (f + 0.02) / 0.04)          # transición suave en la muñeca
        d = {b.name: dist_seg(p, b.head_local, b.tail_local) for b in mano}
        cerca = sorted(d.items(), key=lambda x: x[1])[:3]
        pes = {n: 1.0 / max(dd, 0.004) ** 4 for n, dd in cerca}
        tot = sum(pes.values())
        # lo que tenía el antebrazo se conserva en la transición
        for g in v.groups:
            nombre = obj.vertex_groups[g.group].name
            if nombre.startswith(P + L + "Hand"): obj.vertex_groups[g.group].remove([v.index])
        resto = 1.0 - mezcla
        for g in list(v.groups): g.weight *= resto
        for n, wv in pes.items(): vg[n].add([v.index], mezcla * wv / tot, 'ADD')
bpy.ops.object.select_all(action='DESELECT'); obj.select_set(True); bpy.context.view_layer.objects.active = obj
bpy.ops.object.mode_set(mode='WEIGHT_PAINT')
bpy.ops.object.vertex_group_smooth(group_select_mode='BONE_DEFORM', factor=0.5, repeat=2)
bpy.ops.object.vertex_group_normalize_all(group_select_mode='BONE_DEFORM', lock_active=False)
bpy.ops.object.vertex_group_limit_total(group_select_mode='BONE_DEFORM', limit=4)   # Unity: 4 huesos por vértice
bpy.ops.object.vertex_group_normalize_all(group_select_mode='BONE_DEFORM', lock_active=False)
bpy.ops.object.mode_set(mode='OBJECT')
sin = sum(1 for v in me.vertices if not any(g.weight > 0.001 for g in v.groups))
print("HUESOS", len(arm.bones), "SIN_PESO", sin)

rig.data.display_type = 'STICK'; rig.show_in_front = True
bpy.ops.wm.save_as_mainfile(filepath=SALIDA, compress=True)
print("GUARDADO", SALIDA)
