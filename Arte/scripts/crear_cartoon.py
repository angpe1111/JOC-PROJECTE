"""
Personajes cartoon para "Caiguda del CPD": cabezones, redondeados, colores planos.
Crea en un paso el modelo, el esqueleto (nombres de Unity Humanoid), las animaciones
del juego, el FBX y capturas para revisarlo.

Uso (desde la carpeta JUEGO):
    blender --background --python Arte/scripts/crear_cartoon.py -- Persona_2

Sin nombre genera todos los de PERSONAJES. Por cada uno, en Arte/Personajes/Cartoon/:
    <Nombre>.blend, <Nombre>.fbx (malla + esqueleto + animaciones + texturas)
    Capturas/<Nombre>_frente.png, _34.png, _cara.png y anim/<Animacion>_<fotograma>.png

Medidas en metros. El personaje mira a -Y (vista frontal de Blender); su izquierda es +X.
"""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

CARPETA = os.path.join(os.getcwd(), "Arte", "Personajes", "Cartoon")


def srgb(hex_color):
    """Color en hexadecimal (como en un editor de imágenes) a color lineal de Blender."""
    h = hex_color.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in c)


# ---------------------------------------------------------------------------
# Personajes
# ---------------------------------------------------------------------------
PERSONAJES = {
    "Persona_2": {
        # Fotos en Arte/Referencias/Persona_2. Pelo negro desfilado con flequillo largo
        # hacia su izquierda, gafas rectangulares azul marino, camiseta negra de manga
        # larga, pantalón negro de cuadros finos y zapatillas oscuras.
        "piel": "#E8BC9E",
        "labios": "#C98B7E",
        "pelo": "#1B1B22",
        "peinado": "desfilado_lado",
        "ojos": "#2B1A12",
        "ojos_alto": 0.85,                  # ojos algo rasgados (1 = redondos)
        "gafas": "#1E2847",
        "camiseta": "#1F1F25",
        "manga_larga": True,
        "pantalon": "#24252C",
        "cuadros": "#5E606B",               # líneas del pantalón (None = liso)
        "zapatos": "#2C2C31",
        "suela": "#EDEDED",
        "mejillas": 1.08,                   # cara algo más llena (1 = normal)
    },
}

# ---------------------------------------------------------------------------
# Proporciones del cuerpo (todo el personaje mide ~1,1 m)
# ---------------------------------------------------------------------------
CABEZA_Z, CABEZA_R = 0.86, 0.2
HOMBRO = Vector((0.15, 0, 0.6))
CODO_X, MUÑECA_X = 0.31, 0.45
CADERA = Vector((0.075, 0, 0.34))
RODILLA_Z, TOBILLO_Z = 0.2, 0.075


# ---------------------------------------------------------------------------
# Utilidades de geometría
# ---------------------------------------------------------------------------
def limpiar():
    bpy.ops.wm.read_homefile(use_empty=True)
    bpy.context.scene.world = bpy.data.worlds.new("Mundo")


def material(nombre, hex_color, rugosidad=0.6):
    mat = bpy.data.materials.get(nombre) or bpy.data.materials.new(nombre)
    mat.use_nodes = True
    c = (*srgb(hex_color), 1.0)
    mat.diffuse_color = c
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = c
    bsdf.inputs["Roughness"].default_value = rugosidad
    bsdf.inputs["Specular IOR Level"].default_value = 0.3
    return mat


def material_cuadros(nombre, fondo, lineas, archivo):
    tam, cada, grosor = 32, 8, 1         # cuadros finos
    img = bpy.data.images.new(nombre, tam, tam)
    f, l = srgb(fondo), srgb(lineas)
    # Los píxeles de una imagen se guardan en sRGB: se pasan los hex directamente
    fh = [int(fondo.lstrip("#")[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    lh = [int(lineas.lstrip("#")[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    px = []
    for y in range(tam):
        for x in range(tam):
            linea = (x % cada) < grosor or (y % cada) < grosor
            px.extend((*(lh if linea else fh), 1.0))
    img.pixels = px
    img.filepath_raw = archivo
    img.file_format = "PNG"
    img.save()
    mat = material(nombre, fondo)
    tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
    tex.image = img
    tex.interpolation = "Closest"
    mat.node_tree.links.new(tex.outputs["Color"], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    return mat


PIEZAS = []   # (objeto, regla de pesos)


def registrar(obj, mat, pesos):
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.shade_smooth()
    PIEZAS.append((obj, pesos))
    return obj


def elipsoide(centro, radios, mat, pesos, seg=20, anillos=12, giro=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=anillos, radius=1, location=centro)
    obj = bpy.context.active_object
    obj.scale = radios
    if giro is not None:
        obj.rotation_mode = "QUATERNION"
        obj.rotation_quaternion = giro
    return registrar(obj, mat, pesos)


def capsula(a, b, radio, mat, pesos, seg=16):
    """Elipsoide estirado entre dos puntos: brazos y piernas redondeados."""
    a, b = Vector(a), Vector(b)
    eje = b - a
    giro = eje.to_track_quat("Z", "Y")
    return elipsoide((a + b) / 2, (radio, radio, eje.length / 2 + radio * 0.6), mat, pesos, seg=seg, anillos=10, giro=giro)


def caja_redonda(centro, medidas, mat, pesos, giro=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=centro, rotation=giro)
    obj = bpy.context.active_object
    obj.scale = medidas
    mod = obj.modifiers.new("Bisel", "BEVEL")
    mod.width = min(medidas) * 0.45
    mod.segments = 3
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier="Bisel")
    return registrar(obj, mat, pesos)


def borrar_vertices(obj, condicion):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if condicion(v.co)], context="VERTS")
    bm.to_mesh(obj.data)
    bm.free()


# ---------------------------------------------------------------------------
# Pesos: cada vértice se reparte entre huesos según su posición
# ---------------------------------------------------------------------------
def tramos(t, puntos):
    """puntos = [(t0, hueso0), (t1, hueso1), ...]; interpola entre los dos que rodean t."""
    if t <= puntos[0][0]:
        return {puntos[0][1]: 1.0}
    for (t0, h0), (t1, h1) in zip(puntos, puntos[1:]):
        if t <= t1:
            w = (t - t0) / max(t1 - t0, 1e-6)
            return {h0: 1 - w, h1: w} if h0 != h1 else {h0: 1.0}
    return {puntos[-1][1]: 1.0}


def fijo(hueso):
    return lambda co: {hueso: 1.0}


def pesos_tronco(co):
    return tramos(co.z, [(0.36, "Hips"), (0.44, "Spine"), (0.52, "Spine"), (0.58, "Chest"), (0.64, "Chest"), (0.7, "Neck")])


def pesos_brazo(lado):
    return lambda co: tramos(abs(co.x), [(0.12, "Chest"), (0.17, f"{lado}UpperArm"), (0.29, f"{lado}UpperArm"),
                                         (0.33, f"{lado}LowerArm"), (0.43, f"{lado}LowerArm"), (0.47, f"{lado}Hand")])


def pesos_pierna(lado):
    return lambda co: tramos(-co.z, [(-0.38, "Hips"), (-0.31, f"{lado}UpperLeg"), (-0.23, f"{lado}UpperLeg"),
                                     (-0.18, f"{lado}LowerLeg"), (-0.1, f"{lado}LowerLeg"), (-0.07, f"{lado}Foot")])


def aplicar_pesos(obj, regla):
    for v in obj.data.vertices:
        for hueso, w in regla(v.co).items():
            if w <= 0:
                continue
            grupo = obj.vertex_groups.get(hueso) or obj.vertex_groups.new(name=hueso)
            grupo.add([v.index], w, "ADD")


# ---------------------------------------------------------------------------
# Modelo
# ---------------------------------------------------------------------------
def crear_modelo(nombre, p):
    PIEZAS.clear()
    m = {
        "piel": material("Piel", p["piel"], 0.55),
        "labios": material("Labios", p["labios"], 0.5),
        "pelo": material("Pelo", p["pelo"], 0.5),
        "blanco": material("BlancoOjo", "#FAFAFA", 0.2),
        "ojo": material("Pupila", p["ojos"], 0.15),
        "brillo": material("Brillo", "#FFFFFF", 0.1),
        "camiseta": material("Camiseta", p["camiseta"], 0.8),
        "zapatos": material("Zapatos", p["zapatos"], 0.6),
        "suela": material("Suela", p["suela"], 0.6),
    }
    if p.get("cuadros"):
        m["pantalon"] = material_cuadros("Pantalon", p["pantalon"], p["cuadros"], os.path.join(CARPETA, f"{nombre}_pantalon.png"))
    else:
        m["pantalon"] = material("Pantalon", p["pantalon"], 0.8)

    cabeza = fijo("Head")
    zc, r = CABEZA_Z, CABEZA_R
    ancho = p.get("mejillas", 1.0)

    # --- Cabeza y cara ---
    elipsoide((0, 0, zc), (r * ancho, r * 0.95, r), m["piel"], cabeza, seg=28, anillos=18)
    for s in (-1, 1):
        elipsoide((s * r * ancho * 0.98, 0.01, zc - 0.01), (0.022, 0.04, 0.05), m["piel"], cabeza, seg=12, anillos=8)  # orejas
    elipsoide((0, -r * 0.95 - 0.005, zc - 0.035), (0.028, 0.022, 0.024), m["piel"], cabeza, seg=12, anillos=8)       # nariz
    frente = -r * 0.95
    alto_ojo = p.get("ojos_alto", 1.0)
    for s in (-1, 1):
        x, z = s * 0.075, zc + 0.015
        elipsoide((x, frente + 0.018, z), (0.034, 0.014, 0.04 * alto_ojo), m["blanco"], cabeza, seg=16, anillos=10)
        elipsoide((x, frente + 0.006, z - 0.004), (0.021, 0.01, 0.026 * alto_ojo), m["ojo"], cabeza, seg=14, anillos=8)
        elipsoide((x - 0.008, frente + 0.0, z + 0.008), (0.006, 0.004, 0.006), m["brillo"], cabeza, seg=8, anillos=6)
        caja_redonda((x, frente + 0.012, z + 0.058), (0.07, 0.016, 0.016), m["pelo"], cabeza, giro=(0, s * 0.12, 0))  # cejas
    elipsoide((0, frente + 0.012, zc - 0.085), (0.032, 0.012, 0.011), m["labios"], cabeza, seg=14, anillos=8)        # boca

    # --- Pelo ---
    if p["peinado"] == "desfilado_lado":
        crear_pelo_desfilado(m["pelo"], zc, r, ancho, frente)
    else:
        casquete = elipsoide((0, 0.012, zc + 0.012), (r * ancho * 1.07, r * 1.04, r * 1.06), m["pelo"], cabeza, seg=28, anillos=18)
        borrar_vertices(casquete, lambda co: (co.y < -0.02 and co.z < zc + 0.07) or co.z < zc - 0.06)

    # --- Gafas ---
    if p.get("gafas"):
        crear_gafas(p["gafas"], frente, zc + 0.015)

    # --- Cuello y tronco ---
    capsula((0, 0, 0.62), (0, 0, 0.7), 0.055, m["piel"], lambda co: tramos(co.z, [(0.64, "Chest"), (0.67, "Neck"), (0.72, "Head")]))
    elipsoide((0, 0, 0.5), (0.165, 0.125, 0.18), m["camiseta"], pesos_tronco, seg=20, anillos=14)
    cintura = elipsoide((0, 0, 0.35), (0.15, 0.115, 0.075), m["pantalon"], lambda co: {"Hips": 1.0}, seg=18, anillos=10)
    for d in cintura.data.uv_layers.active.data:
        d.uv = d.uv * Vector((6, 2))

    # --- Brazos en T (pose de reposo para el esqueleto) ---
    for s, lado in ((1, "Left"), (-1, "Right")):
        hombro = Vector((s * 0.13, 0, HOMBRO.z))
        codo = Vector((s * CODO_X, 0, HOMBRO.z))
        muñeca = Vector((s * MUÑECA_X, 0, HOMBRO.z))
        capsula(hombro, codo, 0.05, m["camiseta"], pesos_brazo(lado))
        antebrazo = m["camiseta"] if p.get("manga_larga") else m["piel"]
        capsula(codo, muñeca - Vector((s * 0.02, 0, 0)), 0.045, antebrazo, pesos_brazo(lado))
        elipsoide(muñeca + Vector((s * 0.035, 0, 0)), (0.05, 0.045, 0.042), m["piel"], fijo(f"{lado}Hand"), seg=14, anillos=10)
        elipsoide(muñeca + Vector((s * 0.025, -0.04, 0.005)), (0.018, 0.022, 0.018), m["piel"], fijo(f"{lado}Hand"), seg=10, anillos=6)  # pulgar

    # --- Piernas y zapatillas ---
    for s, lado in ((1, "Left"), (-1, "Right")):
        x = s * CADERA.x
        pierna = capsula((x, 0, 0.33), (x, 0, 0.1), 0.06, m["pantalon"], pesos_pierna(lado))
        for d in pierna.data.uv_layers.active.data:      # cuadros pequeños: la textura se repite más
            d.uv = d.uv * Vector((4, 3))
        elipsoide((x, -0.03, 0.055), (0.062, 0.1, 0.045), m["zapatos"], fijo(f"{lado}Foot"), seg=16, anillos=10)
        elipsoide((x, -0.03, 0.018), (0.066, 0.104, 0.02), m["suela"], fijo(f"{lado}Foot"), seg=16, anillos=8)

    # Pesos y unión en un solo objeto
    for obj, regla in PIEZAS:
        aplicar_pesos(obj, regla)
    bpy.ops.object.select_all(action="DESELECT")
    for obj, _ in PIEZAS:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = PIEZAS[0][0]
    bpy.ops.object.join()
    cuerpo = bpy.context.active_object
    cuerpo.name = nombre
    return cuerpo


def crear_pelo_desfilado(mat, zc, r, ancho, frente):
    """Una sola pieza de pelo: cubre la cabeza, cae por los lados y la nuca hasta el cuello,
    con las puntas en zigzag (desfilado); deja la cara al aire. Más un flequillo plano y
    largo que cruza la frente hacia su izquierda (+X) y tapa media ceja y medio ojo."""
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=20, radius=1, location=(0, 0, 0))
    pelo = bpy.context.active_object
    bm = bmesh.new()
    bm.from_mesh(pelo.data)
    for v in bm.verts:
        x, y, z = v.co
        x, y, z = x * r * ancho * 1.08, y * r * 1.06 + 0.012, z * r * 1.07
        if z < 0:                                   # la mitad de abajo se alarga hasta el cuello
            z *= 1.25
            x *= 1.0 + z * 0.4                      # y se recoge un poco al bajar
        v.co = Vector((x, y, z + zc + 0.012))
    # Hueco de la cara: todo lo que queda por delante y por debajo de la frente
    cara = [v for v in bm.verts if v.co.y < -0.035 and v.co.z < zc + 0.075 and abs(v.co.x) < r * ancho * 0.98]
    bajo = [v for v in bm.verts if v.co.z < zc - 0.19]
    bmesh.ops.delete(bm, geom=list(set(cara + bajo)), context="VERTS")
    # Puntas en zigzag: los vértices del borde de abajo, uno sí y otro no, bajan más
    borde = sorted((v for v in bm.verts if v.is_boundary and v.co.z < zc - 0.1),
                   key=lambda v: math.atan2(v.co.x, v.co.y))
    for i, v in enumerate(borde):
        if i % 2 == 0:
            v.co.z -= 0.045
            v.co += Vector((v.co.x, v.co.y, 0)).normalized() * 0.012
    # Grosor para que no se vea por dentro
    bm.to_mesh(pelo.data)
    bm.free()
    grosor = pelo.modifiers.new("Grosor", "SOLIDIFY")
    grosor.thickness = 0.012
    bpy.context.view_layer.objects.active = pelo
    bpy.ops.object.modifier_apply(modifier="Grosor")
    registrar(pelo, mat, fijo("Head"))

    # Flequillo: tres mechones planos superpuestos que bajan en diagonal hacia +X
    for (cx, cz, rx, rz, ang) in [(0.02, zc + 0.095, 0.11, 0.05, -28), (0.075, zc + 0.05, 0.075, 0.045, -40),
                                  (-0.07, zc + 0.12, 0.08, 0.04, -15)]:
        giro = Matrix.Rotation(math.radians(ang), 4, "Y").to_quaternion()
        elipsoide((cx, frente - 0.012, cz), (rx, 0.022, rz), mat, fijo("Head"), seg=18, anillos=10, giro=giro)


def crear_gafas(color, frente, z_ojos):
    mat = material("Gafas", color, 0.25)
    piezas = []
    ancho, alto, t = 0.092, 0.066, 0.009

    def tubo(puntos, cerrado):
        curva = bpy.data.curves.new("Gafas", "CURVE")
        curva.dimensions = "3D"
        curva.bevel_depth = t / 2
        curva.bevel_resolution = 2
        sp = curva.splines.new("POLY")
        sp.points.add(len(puntos) - 1)
        for pt, co in zip(sp.points, puntos):
            pt.co = (*co, 1.0)
        sp.use_cyclic_u = cerrado
        obj = bpy.data.objects.new("Gafas", curva)
        bpy.context.scene.collection.objects.link(obj)
        curva.materials.append(mat)
        piezas.append(obj)

    y = frente - 0.03
    for s in (-1, 1):
        cx = s * 0.079
        borde = []
        for i in range(32):
            a = 2 * math.pi * i / 32
            c, sn = math.cos(a), math.sin(a)
            borde.append(Vector((cx + ancho / 2 * math.copysign(abs(c) ** 0.5, c), y,
                                 z_ojos + alto / 2 * math.copysign(abs(sn) ** 0.5, sn))))
        tubo(borde, True)
        ext = Vector((s * (0.079 + ancho / 2), y, z_ojos + alto * 0.25))
        tubo([ext, ext + Vector((s * 0.035, 0.08, 0)), ext + Vector((s * 0.045, 0.19, -0.02))], False)
    tubo([Vector((-0.079 + ancho / 2, y, z_ojos + 0.012)), Vector((0, y - 0.004, z_ojos + 0.018)),
          Vector((0.079 - ancho / 2, y, z_ojos + 0.012))], False)

    bpy.ops.object.select_all(action="DESELECT")
    for o in piezas:
        o.select_set(True)
    bpy.context.view_layer.objects.active = piezas[0]
    bpy.ops.object.convert(target="MESH")
    bpy.ops.object.join()
    gafas = bpy.context.active_object
    PIEZAS.append((gafas, fijo("Head")))
    gafas.data.materials.clear()
    gafas.data.materials.append(mat)
    bpy.ops.object.shade_smooth()


# ---------------------------------------------------------------------------
# Esqueleto (nombres que Unity reconoce solo como Humanoid)
# ---------------------------------------------------------------------------
def crear_esqueleto(nombre, cuerpo):
    datos = bpy.data.armatures.new(nombre + "_esqueleto")
    rig = bpy.data.objects.new(nombre + "_esqueleto", datos)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")

    def hueso(n, cabeza, cola, padre=None, unido=False):
        b = datos.edit_bones.new(n)
        b.head, b.tail = Vector(cabeza), Vector(cola)
        if padre:
            b.parent = datos.edit_bones[padre]
            b.use_connect = unido
        return b

    hueso("Hips", (0, 0, 0.34), (0, 0, 0.42))
    hueso("Spine", (0, 0, 0.42), (0, 0, 0.53), "Hips", True)
    hueso("Chest", (0, 0, 0.53), (0, 0, 0.64), "Spine", True)
    hueso("Neck", (0, 0, 0.64), (0, 0, 0.7), "Chest", True)
    hueso("Head", (0, 0, 0.7), (0, 0, 1.08), "Neck", True)
    for s, lado in ((1, "Left"), (-1, "Right")):
        z = HOMBRO.z
        hueso(f"{lado}Shoulder", (s * 0.03, 0, z), (s * 0.13, 0, z), "Chest")
        hueso(f"{lado}UpperArm", (s * 0.13, 0, z), (s * CODO_X, 0, z), f"{lado}Shoulder", True)
        hueso(f"{lado}LowerArm", (s * CODO_X, 0, z), (s * MUÑECA_X, 0, z), f"{lado}UpperArm", True)
        hueso(f"{lado}Hand", (s * MUÑECA_X, 0, z), (s * (MUÑECA_X + 0.09), 0, z), f"{lado}LowerArm", True)
        x = s * CADERA.x
        hueso(f"{lado}UpperLeg", (x, 0, CADERA.z), (x, 0, RODILLA_Z), "Hips")
        hueso(f"{lado}LowerLeg", (x, 0, RODILLA_Z), (x, 0, TOBILLO_Z), f"{lado}UpperLeg", True)
        hueso(f"{lado}Foot", (x, 0, TOBILLO_Z), (x, -0.1, 0.03), f"{lado}LowerLeg", True)
        hueso(f"{lado}Toes", (x, -0.1, 0.03), (x, -0.14, 0.03), f"{lado}Foot", True)
    bpy.ops.object.mode_set(mode="OBJECT")

    cuerpo.parent = rig
    mod = cuerpo.modifiers.new("Esqueleto", "ARMATURE")
    mod.object = rig
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
    return rig


# ---------------------------------------------------------------------------
# Animaciones: cada pose = dirección de cada hueso (en el espacio del esqueleto)
# ---------------------------------------------------------------------------
def animar(rig):
    escena = bpy.context.scene
    escena.render.fps = 30
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="POSE")

    def reiniciar():
        for pb in rig.pose.bones:
            pb.location = (0, 0, 0)
            pb.rotation_quaternion = (1, 0, 0, 0)
        bpy.context.view_layer.update()

    def apuntar(n, d):
        pb = rig.pose.bones.get(n)
        if pb is None:
            return
        destino = Vector(d).normalized()
        actual = pb.matrix.to_3x3() @ Vector((0, 1, 0))
        giro = actual.rotation_difference(destino).to_matrix().to_4x4()
        c = pb.matrix.translation.copy()
        pb.matrix = Matrix.Translation(c) @ giro @ Matrix.Translation(-c) @ pb.matrix
        bpy.context.view_layer.update()

    def mover_caderas(d):
        pb = rig.pose.bones["Hips"]
        mm = pb.matrix.copy()
        mm.translation += Vector(d)
        pb.matrix = mm
        bpy.context.view_layer.update()

    def suelo():
        return min(min(pb.head.z, pb.tail.z) for pb in rig.pose.bones if pb.name.endswith(("Foot", "Toes")))

    reiniciar()
    suelo_reposo = suelo()

    def aplicar(pose):
        reiniciar()
        for n in ("Spine", "Chest", "Neck", "Head"):
            if n in pose:
                apuntar(n, pose[n])
        for parte in ("UpperLeg", "LowerLeg", "Foot", "UpperArm", "LowerArm", "Hand"):
            for lado in ("Left", "Right"):
                if lado + parte in pose:
                    apuntar(lado + parte, pose[lado + parte])
        if pose.get("apoyar", True):
            mover_caderas((0, 0, suelo_reposo - suelo()))
        if "caderas" in pose:
            mover_caderas(pose["caderas"])

    def sim(parte, d):
        return {"Left" + parte: d, "Right" + parte: (-d[0], d[1], d[2])}

    def con(base, **cambios):
        nueva = dict(base)
        nueva.update(cambios)
        return nueva

    def espejo_pierna_brazo(pose):
        """Intercambia izquierda y derecha (para el segundo paso de la carrera)."""
        nueva = {}
        for k, d in pose.items():
            if isinstance(d, tuple) and k.startswith("Left"):
                nueva["Right" + k[4:]] = (-d[0], d[1], d[2])
            elif isinstance(d, tuple) and k.startswith("Right"):
                nueva["Left" + k[5:]] = (-d[0], d[1], d[2])
            else:
                nueva[k] = d
        return nueva

    QUIETO = {"Spine": (0, 0, 1), "Chest": (0, 0, 1), "Neck": (0, -0.05, 1), "Head": (0, -0.03, 1),
              **sim("UpperArm", (0.35, 0.02, -1)), **sim("LowerArm", (0.15, -0.15, -1)), **sim("Hand", (0.05, -0.1, -1)),
              **sim("UpperLeg", (0.02, 0, -1)), **sim("LowerLeg", (0, 0.02, -1)), **sim("Foot", (0, -1, -0.45))}
    RESPIRA = con(QUIETO, Chest=(0, 0.03, 1), Head=(0, -0.01, 1), **sim("UpperArm", (0.4, 0.03, -1)))

    # Carrera: contacto con la pierna izquierda delante, paso intermedio y el lado contrario
    CONTACTO = con(QUIETO, Spine=(0, -0.12, 1), Chest=(0, -0.1, 1), Head=(0, -0.12, 1),
                   LeftUpperLeg=(0, -0.65, -1), LeftLowerLeg=(0, -0.2, -1), LeftFoot=(0, -1, -0.2),
                   RightUpperLeg=(0, 0.55, -1), RightLowerLeg=(0, 1, -0.55), RightFoot=(0, 0.3, -1),
                   RightUpperArm=(-0.3, -0.6, -1), RightLowerArm=(-0.1, -1, -0.15),
                   LeftUpperArm=(0.3, 0.55, -1), LeftLowerArm=(0.15, 0.1, -1))
    PASO = con(QUIETO, Spine=(0, -0.12, 1), Chest=(0, -0.1, 1), Head=(0, -0.12, 1),
               LeftUpperLeg=(0, 0.1, -1), LeftLowerLeg=(0, 0.25, -1),
               RightUpperLeg=(0, -0.45, -1), RightLowerLeg=(0, 0.6, -0.8), RightFoot=(0, -0.6, -1),
               caderas=(0, 0, 0.025))
    CONTACTO_D, PASO_D = espejo_pierna_brazo(CONTACTO), espejo_pierna_brazo(PASO)

    # Llevando algo con las dos manos delante (disco, batería, caja...)
    BRAZOS_LLEVAR = {**sim("UpperArm", (0.22, -1, -0.45)), **sim("LowerArm", (-0.35, -1, 0.15)), **sim("Hand", (-0.4, -1, 0.1))}
    LLEVAR = [con(p, **BRAZOS_LLEVAR, Chest=(0, 0.03, 1)) for p in (CONTACTO, PASO, CONTACTO_D, PASO_D)]

    # Reparar: inclinado hacia delante, la derecha golpea/atornilla y la izquierda sujeta
    REPARAR_A = con(QUIETO, Spine=(0, -0.35, 1), Chest=(0, -0.25, 1), Head=(0, -0.5, 1),
                    **sim("UpperLeg", (0.05, -0.25, -1)), **sim("LowerLeg", (0, 0.3, -1)),
                    LeftUpperArm=(0.25, -0.9, -0.6), LeftLowerArm=(-0.2, -1, -0.5),
                    RightUpperArm=(-0.3, -0.7, -0.35), RightLowerArm=(0.0, -0.45, 1))
    REPARAR_B = con(REPARAR_A, RightUpperArm=(-0.25, -0.9, -0.55), RightLowerArm=(0.1, -1, -0.7))

    # Lanzar: brazos atrás por encima de la cabeza y suelta hacia delante
    PREPARA = con(QUIETO, Spine=(0, 0.15, 1), Chest=(0, 0.2, 1), Head=(0, 0.05, 1),
                  **sim("UpperArm", (0.2, 0.25, 1)), **sim("LowerArm", (0.05, 0.7, 0.75)),
                  LeftUpperLeg=(0, -0.3, -1), RightUpperLeg=(0, 0.25, -1))
    SUELTA = con(QUIETO, Spine=(0, -0.25, 1), Chest=(0, -0.3, 1), Head=(0, -0.2, 1),
                 **sim("UpperArm", (0.2, -1, 0.35)), **sim("LowerArm", (0.08, -1, 0.15)),
                 LeftUpperLeg=(0, -0.35, -1), RightUpperLeg=(0, 0.3, -1))

    # Extintor: las dos manos delante apuntando hacia abajo, barriendo de lado a lado
    EXTINTOR_A = con(QUIETO, Chest=(0.1, -0.12, 1), Spine=(0, -0.08, 1),
                     RightUpperArm=(-0.15, -1, -0.45), RightLowerArm=(0.05, -1, -0.35),
                     LeftUpperArm=(0.3, -0.9, -0.6), LeftLowerArm=(-0.25, -1, -0.1),
                     LeftUpperLeg=(0.05, -0.2, -1), RightUpperLeg=(-0.05, 0.2, -1))
    EXTINTOR_B = con(EXTINTOR_A, Chest=(-0.1, -0.12, 1))

    # Resbalar: pies hacia delante, cae sentado agitando los brazos y se levanta
    RESBALA = con(QUIETO, Spine=(0, 0.45, 1), Chest=(0, 0.35, 1), Head=(0, 0.3, 1),
                  **sim("UpperLeg", (0.05, -1, -0.35)), **sim("LowerLeg", (0, -1, -0.1)),
                  **sim("UpperArm", (0.8, 0.1, 0.6)), **sim("LowerArm", (0.6, 0, 1)),
                  apoyar=False, caderas=(0, 0.05, -0.05))
    SENTADO_SUELO = con(QUIETO, Spine=(0, 0.2, 1), Chest=(0, 0.1, 1), Head=(0, -0.1, 1),
                        **sim("UpperLeg", (0.1, -1, 0.05)), **sim("LowerLeg", (0.05, -1, -0.1)), **sim("Foot", (0, -0.4, 1)),
                        **sim("UpperArm", (0.45, 0.4, -1)), **sim("LowerArm", (0.2, 0.3, -1)),
                        apoyar=False, caderas=(0, 0.05, -0.27))

    # Celebrar: se agacha, salta con los brazos arriba y aterriza
    AGACHA = con(QUIETO, Spine=(0, -0.2, 1), **sim("UpperLeg", (0.05, -0.6, -1)), **sim("LowerLeg", (0, 0.5, -1)),
                 **sim("UpperArm", (0.5, -0.1, -1)))
    SALTO = con(QUIETO, Chest=(0, 0.1, 1), Head=(0, 0.15, 1), **sim("UpperArm", (0.55, -0.05, 1)),
                **sim("LowerArm", (0.3, -0.05, 1)), **sim("UpperLeg", (0.05, -0.25, -1)), **sim("LowerLeg", (0, 0.4, -1)),
                apoyar=False, caderas=(0, 0, 0.12))

    animaciones = {
        "Quieto": [(0, QUIETO), (30, RESPIRA), (60, QUIETO)],
        "Correr": [(0, CONTACTO), (4, PASO), (8, CONTACTO_D), (12, PASO_D), (16, CONTACTO)],
        "CorrerLlevando": [(0, LLEVAR[0]), (4, LLEVAR[1]), (8, LLEVAR[2]), (12, LLEVAR[3]), (16, LLEVAR[0])],
        "Reparar": [(0, REPARAR_A), (6, REPARAR_B), (12, REPARAR_A)],
        "Lanzar": [(0, con(QUIETO, **BRAZOS_LLEVAR)), (7, PREPARA), (11, SUELTA), (22, QUIETO)],
        "Extintor": [(0, EXTINTOR_A), (15, EXTINTOR_B), (30, EXTINTOR_A)],
        "Resbalar": [(0, CONTACTO), (5, RESBALA), (12, SENTADO_SUELO), (30, SENTADO_SUELO), (42, AGACHA), (50, QUIETO)],
        "Celebrar": [(0, QUIETO), (6, AGACHA), (13, SALTO), (20, AGACHA), (28, QUIETO)],
    }

    rig.animation_data_create()
    for n_anim, claves in animaciones.items():
        accion = bpy.data.actions.new(n_anim)
        accion.use_fake_user = True
        rig.animation_data.action = accion
        for f, pose in claves:
            aplicar(pose)
            for pb in rig.pose.bones:
                pb.keyframe_insert("rotation_quaternion", frame=f)
                pb.keyframe_insert("location", frame=f)
        print(f"[cartoon] animación {n_anim}: {claves[-1][0]} fotogramas")
    rig.animation_data.action = None
    reiniciar()
    bpy.ops.object.mode_set(mode="OBJECT")
    return list(animaciones)


# ---------------------------------------------------------------------------
# Exportación y capturas
# ---------------------------------------------------------------------------
def exportar(nombre, rig, cuerpo):
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    cuerpo.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(CARPETA, f"{nombre}.fbx"), use_selection=True,
        object_types={"ARMATURE", "MESH"}, add_leaf_bones=False, use_armature_deform_only=True,
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        path_mode="COPY", embed_textures=True, mesh_smooth_type="FACE",
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True)


def preparar_render():
    escena = bpy.context.scene
    for motor in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
        try:
            escena.render.engine = motor
            break
        except TypeError:
            continue
    escena.view_settings.view_transform = "Standard"     # colores planos y vivos, de cartoon
    mundo = escena.world
    mundo.use_nodes = True
    fondo = mundo.node_tree.nodes["Background"]
    fondo.inputs["Color"].default_value = (*srgb("#8E9AAB"), 1)
    fondo.inputs["Strength"].default_value = 0.9
    sol = bpy.data.objects.new("Sol", bpy.data.lights.new("Sol", "SUN"))
    sol.data.energy = 3.0
    sol.data.angle = math.radians(25)
    sol.rotation_euler = (math.radians(50), 0, math.radians(35))
    escena.collection.objects.link(sol)
    suelo = bpy.data.meshes.new("Suelo")
    suelo.from_pydata([(-3, -3, 0), (3, -3, 0), (3, 3, 0), (-3, 3, 0)], [], [(0, 1, 2, 3)])
    obj = bpy.data.objects.new("Suelo", suelo)
    escena.collection.objects.link(obj)
    suelo.materials.append(material("SueloCPD", "#5A6372", 0.8))
    cam = bpy.data.objects.new("Camara", bpy.data.cameras.new("Camara"))
    escena.collection.objects.link(cam)
    escena.camera = cam
    return escena, cam, [sol, obj]


def foto(escena, cam, ruta, pos, mira, lente=50, res=(800, 1000)):
    cam.location = pos
    cam.rotation_euler = (Vector(mira) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = lente
    escena.render.resolution_x, escena.render.resolution_y = res
    escena.render.filepath = ruta
    bpy.ops.render.render(write_still=True)


def capturas(nombre, rig, animaciones):
    escena, cam, extra = preparar_render()
    salida = os.path.join(CARPETA, "Capturas")
    os.makedirs(os.path.join(salida, "anim"), exist_ok=True)
    foto(escena, cam, os.path.join(salida, f"{nombre}_frente.png"), (0, -3.2, 0.75), (0, 0, 0.55))
    foto(escena, cam, os.path.join(salida, f"{nombre}_34.png"), (2.2, -2.6, 1.6), (0, 0, 0.5))
    foto(escena, cam, os.path.join(salida, f"{nombre}_cara.png"), (0.45, -1.35, 1.0), (0, 0, 0.84), lente=70)
    # Cámara alta como la del juego, y fotogramas clave de cada animación
    momentos = {"Quieto": [0], "Correr": [0, 4], "CorrerLlevando": [0], "Reparar": [0, 6], "Lanzar": [7, 11],
                "Extintor": [0], "Resbalar": [5, 20], "Celebrar": [6, 13]}
    for n_anim in animaciones:
        rig.animation_data.action = bpy.data.actions[n_anim]
        for f in momentos.get(n_anim, [0]):
            escena.frame_set(f)
            foto(escena, cam, os.path.join(salida, "anim", f"{n_anim}_{f:02d}.png"), (2.0, -2.4, 1.9), (0, 0, 0.45),
                 res=(500, 560))
    rig.animation_data.action = None
    escena.frame_set(0)
    for o in extra + [cam]:
        bpy.data.objects.remove(o)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    os.makedirs(CARPETA, exist_ok=True)
    for nombre in args or list(PERSONAJES):
        limpiar()
        p = PERSONAJES[nombre]
        cuerpo = crear_modelo(nombre, p)
        rig = crear_esqueleto(nombre, cuerpo)
        animaciones = animar(rig)
        exportar(nombre, rig, cuerpo)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(CARPETA, f"{nombre}.blend"))
        capturas(nombre, rig, animaciones)
        tris = sum(len(f.vertices) - 2 for f in cuerpo.data.polygons)
        print(f"[cartoon] {nombre}: {tris} triángulos, {len(animaciones)} animaciones")


if __name__ == "__main__":   # al importarlo desde otro script (crear_monigote.py) no se ejecuta
    main()
