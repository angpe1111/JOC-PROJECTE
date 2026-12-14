"""Separa el personaje en partes (piel, pelo, ropa, zapatos, ojos...) según el color de su textura,
cada una con su material. Mantiene esqueleto, pesos y animaciones (cada parte sigue al mismo rig).
Uso: blender --background Personaje.blend --python separar_partes.py -- <Malla> [--ver]"""
import bpy, bmesh, sys, colorsys
import numpy as np

args = sys.argv[sys.argv.index("--") + 1:]
MALLA = args[0]; VER = "--ver" in args
o = bpy.data.objects[MALLA]; me = o.data
base = me.materials[0]
img = [n.image for n in base.node_tree.nodes if n.type == 'TEX_IMAGE' and any(l.to_socket.name == 'Base Color' for l in n.outputs[0].links)][0]
w, h = img.size; px = np.empty(w * h * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(h, w, 4)[:, :, :3]

# (parte, rugosidad, especular) -> materiales que se notan distintos: tela mate, piel suave, ojos brillantes
PARTES = {
    "Piel": (0.55, 0.35), "Pelo": (0.6, 0.3), "Camiseta": (0.85, 0.15), "Pantalon": (0.75, 0.2),
    "Zapatos": (0.5, 0.35), "Ojos": (0.15, 0.6), "Sudadera": (0.85, 0.15), "Panuelo": (0.8, 0.15), "Guantes": (0.6, 0.3),
}

def clasificar_albert(r, g, b, z, y, x=0.0):
    lum = 0.2126 * r + 0.7152 * g + 0.0722 * b
    hh, s, v = colorsys.rgb_to_hsv(r, g, b)
    if z < 0.18: return "Zapatos"
    if abs(x) > 0.25 and 0.55 < z < 1.15: return "Piel"            # manos y antebrazos (cuelgan a los lados)
    if z > 1.62 and lum > 0.45 and s < 0.3 and y < 0.0: return "Ojos"
    if z > 1.45 and lum < 0.24: return "Pelo"                  # pelo y barba
    if r > 0.55 and 0.5 < g / max(r, 1e-3) < 0.85 and s < 0.55: return "Piel"
    if z < 0.95 and r > 1.5 * g and r > 1.7 * b: return "Pantalon"
    if 0.55 < z < 1.62 and g / max(r, 1e-3) > 0.78 and b < 0.9 * g: return "Camiseta"
    if z > 1.45: return "Piel" if lum > 0.3 else "Pelo"
    if z < 0.95: return "Pantalon"
    return "Camiseta" if lum < 0.45 else "Piel"

def clasificar_poxe(r, g, b, z, y, x=0.0):
    lum = 0.2126 * r + 0.7152 * g + 0.0722 * b
    hh, s, v = colorsys.rgb_to_hsv(r, g, b)
    if z < 0.14: return "Zapatos"
    if s > 0.55 and r > 0.5 and g < 0.45 and 1.0 < z < 1.35: return "Panuelo"   # pañuelo naranja del cuello
    if z > 1.5 and y < -0.2 and lum > 0.4 and s < 0.25: return "Ojos"
    piel = r > 0.45 and 0.45 < g / max(r, 1e-3) < 0.85 and s > 0.2
    if abs(x) > 0.25 and 0.5 < z < 0.86: return "Piel" if piel else "Guantes"   # manos con guantes sin dedos
    if piel: return "Piel"
    if z > 1.52 and y < -0.22 and z < 1.75: return "Pelo" if lum < 0.3 else "Piel"   # cara: cejas = pelo; ojos = piel
    if z > 1.52: return "Pelo"                                                  # todo lo de arriba de la cabeza que no es cara
    if z > 1.0 and y > 0.2: return "Pelo"                                       # la coleta, por detrás
    if b > r * 1.05 and z < 0.75: return "Pantalon"                              # vaqueros
    if z < 0.62: return "Pantalon"
    return "Sudadera"


clasificar = clasificar_albert if MALLA == "Albert" else clasificar_poxe

bm = bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
uv = bm.loops.layers.uv.active
mw = o.matrix_world
etiqueta = []
for f in bm.faces:
    c = np.zeros(3)
    for l in f.loops:
        u, v = l[uv].uv; c += px[min(h - 1, int(v % 1 * h)), min(w - 1, int(u % 1 * w))]
    c /= len(f.loops); cen = mw @ f.calc_center_median()
    etiqueta.append(clasificar(c[0], c[1], c[2], cen.z, cen.y, cen.x))
# limpiar motas: si casi todos los vecinos son de otra parte, se cambia (3 pasadas)
for _ in range(3):
    nueva = list(etiqueta)
    for f in bm.faces:
        vec = [etiqueta[g.index] for e in f.edges for g in e.link_faces if g.index != f.index]
        if not vec: continue
        mas = max(set(vec), key=vec.count)
        if mas != etiqueta[f.index] and vec.count(mas) >= len(vec) * 0.75: nueva[f.index] = mas
    etiqueta = nueva

# partes con muy pocas caras no merecen material propio: se quedan en la piel
for n in set(etiqueta):
    if etiqueta.count(n) < 60: etiqueta = ["Piel" if e == n else e for e in etiqueta]
nombres = sorted(set(etiqueta), key=lambda n: list(PARTES).index(n))
me.materials.clear()
colores_ver = {"Piel": (0.9, 0.6, 0.5), "Pelo": (0.2, 0.1, 0.05), "Camiseta": (0.2, 0.7, 0.2), "Pantalon": (0.8, 0.1, 0.1), "Zapatos": (0.2, 0.2, 0.9),
               "Ojos": (1, 1, 0), "Sudadera": (0.3, 0.3, 0.3), "Panuelo": (1, 0.5, 0), "Guantes": (0.6, 0, 0.6)}
for n in nombres:
    m = base.copy(); m.name = f"{MALLA}_{n}"
    bsdf = next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED')
    # rugosidad fija por parte (en vez del mapa genérico) para que cada material se note
    for l in list(bsdf.inputs["Roughness"].links): m.node_tree.links.remove(l)
    bsdf.inputs["Roughness"].default_value = PARTES[n][0]
    if VER:
        for l in list(bsdf.inputs["Base Color"].links): m.node_tree.links.remove(l)
        bsdf.inputs["Base Color"].default_value = (*colores_ver[n], 1)
        m.diffuse_color = (*colores_ver[n], 1)
    me.materials.append(m)
for f in bm.faces: f.material_index = nombres.index(etiqueta[f.index])
bm.to_mesh(me); bm.free()
print("PARTES", {n: etiqueta.count(n) for n in nombres})

if not VER:
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.separate(type='MATERIAL'); bpy.ops.object.mode_set(mode='OBJECT')
    for ob in [x for x in bpy.data.objects if x.type == 'MESH' and (x.name == MALLA or x.name.startswith(MALLA + "."))]:
        ob.name = ob.data.materials[0].name; ob.data.name = ob.name
        # quitar grupos de vértices vacíos de cada parte
        usados = {g.group for v in ob.data.vertices for g in v.groups if g.weight > 0}
        for vg in [vg for vg in ob.vertex_groups if vg.index not in usados]: ob.vertex_groups.remove(vg)
    print("OBJETOS", sorted(x.name for x in bpy.data.objects if x.type == 'MESH'))
    bpy.ops.wm.save_mainfile()
