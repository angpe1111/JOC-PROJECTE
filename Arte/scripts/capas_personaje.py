"""Pone el personaje por capas (después de separar_partes.py):
- CUERPO: la piel de siempre + el cuerpo que queda debajo de la ropa (se genera encogiendo la ropa hacia dentro),
  así al quitar o esconder una prenda se ve el cuerpo y no un agujero.
- ROPA: cada prenda con un poco de grosor (bordes de manga y bajos como tela de verdad).
- PELO aparte.
Cada capa en su colección de Blender. Todo sigue al mismo esqueleto con los mismos pesos.
Uso: blender --background Personaje.blend --python capas_personaje.py -- <Prefijo>"""
import bpy, bmesh, sys
import numpy as np

P = sys.argv[sys.argv.index("--") + 1:][0]
ROPA = {"Camiseta": 0.012, "Sudadera": 0.014, "Pantalon": 0.010, "Zapatos": 0.010, "Panuelo": 0.010, "Guantes": 0.006}
GROSOR = {"Camiseta": 0.005, "Sudadera": 0.007, "Pantalon": 0.005, "Zapatos": 0.004, "Panuelo": 0.004, "Guantes": 0.003}

partes = {o.name[len(P) + 1:]: o for o in bpy.data.objects if o.type == 'MESH' and o.name.startswith(P + "_")}
piel = partes.get("Piel")
if not piel: raise SystemExit("primero hay que separar las partes (separar_partes.py)")
if "CuerpoBajoRopa" in [m.name.split("_")[-1] for m in piel.data.materials]: raise SystemExit("ya está por capas")

# color medio de la piel (de su textura) para el cuerpo que va bajo la ropa
mat_piel = piel.data.materials[0]
img = next(n.image for n in mat_piel.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image)
w, h = img.size; px = np.empty(w * h * 4, np.float32); img.pixels.foreach_get(px); px = px.reshape(h, w, 4)
uv = piel.data.uv_layers.active.data
muestras = np.array([px[min(h - 1, int(uv[i].uv[1] % 1 * h)), min(w - 1, int(uv[i].uv[0] % 1 * w))][:3] for i in range(0, len(uv), 3)])
color_piel = tuple(np.median(muestras, axis=0)) + (1.0,)
m_bajo = mat_piel.copy(); m_bajo.name = f"{P}_CuerpoBajoRopa"
bsdf = next(x for x in m_bajo.node_tree.nodes if x.type == 'BSDF_PRINCIPLED')
for l in list(bsdf.inputs["Base Color"].links): m_bajo.node_tree.links.remove(l)
bsdf.inputs["Base Color"].default_value = color_piel; m_bajo.diffuse_color = color_piel
for n in [n for n in m_bajo.node_tree.nodes if n.type == 'TEX_IMAGE']: m_bajo.node_tree.nodes.remove(n)   # color liso, sin textura

# 1) cuerpo bajo la ropa: copia de cada prenda, encogida hacia dentro, con color de piel
copias = []
for nombre, hundir in ROPA.items():
    o = partes.get(nombre)
    if not o: continue
    c = o.copy(); c.data = o.data.copy(); c.name = f"{P}_bajo_{nombre}"
    bpy.context.scene.collection.objects.link(c)
    for mod in list(c.modifiers):
        if mod.type != 'ARMATURE': c.modifiers.remove(mod)
    bm = bmesh.new(); bm.from_mesh(c.data); bm.normal_update()
    for v in bm.verts: v.co -= v.normal * hundir
    bm.to_mesh(c.data); bm.free()
    c.data.materials.clear(); c.data.materials.append(m_bajo)
    copias.append(c)
# se unen a la piel: un solo objeto "Cuerpo"
bpy.ops.object.select_all(action='DESELECT')
for c in copias: c.select_set(True)
piel.select_set(True); bpy.context.view_layer.objects.active = piel
bpy.ops.object.join()
piel.name = f"{P}_Cuerpo"; piel.data.name = piel.name
bpy.ops.object.shade_smooth()

# 2) la ropa con grosor de tela (hacia dentro: por fuera no cambia de tamaño)
for nombre in GROSOR:
    o = partes.get(nombre)
    if not o: continue
    s = o.modifiers.new("Grosor de tela", 'SOLIDIFY')
    s.thickness = GROSOR[nombre]; s.offset = -1.0; s.use_rim = True; s.use_even_offset = False
    s.thickness_clamp = 1.0   # sin esto, en esquinas muy cerradas el grosor sale disparado como un pincho

# 3) colecciones (las "capas" de Blender)
def coleccion(nombre):
    col = bpy.data.collections.get(nombre) or bpy.data.collections.new(nombre)
    if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
    return col
capas = {"Cuerpo": [piel], "Pelo": [partes[n] for n in ("Pelo",) if n in partes], "Ropa": [partes[n] for n in ROPA if n in partes]}
for nombre, objs in capas.items():
    col = coleccion(f"{P} - {nombre}")
    for o in objs:
        for vieja in list(o.users_collection): vieja.objects.unlink(o)
        col.objects.link(o)
print("CAPAS", {k: [o.name for o in v] for k, v in capas.items()}, "color piel", tuple(round(x, 2) for x in color_piel))
bpy.ops.wm.save_mainfile()
