"""
Personajes realistas con MPFB (MakeHuman para Blender).

Requisitos: extensión MPFB instalada en Blender y los paquetes de recursos
makehuman_system_assets y bodyparts05 cargados.

Uso (desde la carpeta JUEGO):
    blender --background --python Arte/scripts/crear_humano_mpfb.py -- Persona_2

Sin nombre genera todas las personas de PERSONAS. Por cada una crea en
Arte/Personajes/:
    <Nombre>.blend  -> para retocar a mano (deslizadores de MPFB incluidos)
    <Nombre>.fbx    -> para Unity: malla + esqueleto "mixamo_unity" + texturas
    <Nombre>_frente.png, <Nombre>_34.png, <Nombre>_cara.png -> vistas previas

Las fotos de referencia van en Arte/Referencias/<Nombre>/ (no se suben a git).
"""

import os
import sys

import bpy
from mathutils import Vector

# ---------------------------------------------------------------------------
# Personas. Fenotipo: valores de 0 a 1 de los deslizadores de MPFB.
# Pelo, ropa, etc.: nombres de carpeta de los recursos instalados.
# ---------------------------------------------------------------------------
PERSONAS = {
    "Persona_2": {
        # Fotos: Arte/Referencias/Persona_2. Delgado y alto, pelo negro a capas
        # con flequillo, gafas rectangulares negras, camiseta negra de manga
        # larga y pantalón negro de cuadros finos.
        "fenotipo": {
            "gender": 0.85, "age": 0.42, "muscle": 0.35, "weight": 0.38,
            "proportions": 0.55, "height": 0.62, "cupsize": 0.5, "firmness": 0.5,
            # Mezcla de formas base de MPFB que mejor encaja con sus rasgos (ojos, pómulos)
            "race": {"asian": 0.55, "caucasian": 0.45, "african": 0.0},
        },
        "piel": "young_asian_male",           # el tono cálido que más se parece a las fotos
        "pelo": "bob01",                      # flequillo largo cruzado hacia un lado
        "color_pelo": (0.025, 0.022, 0.022),
        "rugosidad_pelo": 0.8,                # sin brillo plástico
        "volumen_pelo": 0.97,                 # algo menos abombado (1 = como viene; menos de 0.95 asoman las orejas)
        # Recorte: por debajo de "desde" (m respecto a la altura de los ojos) el pelo
        # se encoge hacia arriba con este factor. Así llega al cuello y no a los hombros.
        # Opcionales para otros peinados (bob01 ya tiene el largo y el flequillo buenos):
        # "recorte_pelo": {"desde": -0.08, "factor": 0.5},
        # "flequillo": {"lado": 1, "barrido": 0.05, "alargar": 0.08, "adelantar": 0.014},
        "cejas": "eyebrow008",                # gruesas y rectas
        "color_cejas": (0.012, 0.01, 0.01),
        "oscurecer_iris": 0.45,               # iris marrón muy oscuro
        # Detalles pintados en la piel (fotos de cerca): bigote fino y poco poblado,
        # y un lunar pequeño en la mejilla, abajo, del lado -X. Ojo: los selfis
        # suelen salir en espejo; si el lunar está en el otro lado, cambia x a 0.038.
        "detalles_piel": {
            "bigote": {"color": (0.05, 0.04, 0.035), "intensidad": 0.3},
            "lunares": [{"x": -0.038, "bajo_nariz": 0.062, "radio_px": 3}],
        },
        # Forma de la cara (deslizadores de MPFB, 0-1), mirando las fotos de cerca:
        # cara llena y redondeada, mejillas con volumen, mandíbula suave y barbilla
        # redonda; ojos algo rasgados; nariz de base y aletas anchas con la punta
        # redondeada; labios gruesos, sobre todo el inferior.
        "cara": {
            "head-round": 0.45, "head-oval": 0.2, "head-scale-horiz-incr": 0.08,
            "chin-width-incr": 0.15, "chin-prominent-decr": 0.15, "chin-height-decr": 0.1,
            "l-cheek-volume-incr": 0.3, "r-cheek-volume-incr": 0.3,
            "l-cheek-bones-incr": 0.15, "r-cheek-bones-incr": 0.15,
            "l-eye-height2-decr": 0.3, "r-eye-height2-decr": 0.3,
            "l-eye-epicanthus-in": 0.25, "r-eye-epicanthus-in": 0.25,
            "nose-width1-incr": 0.3, "nose-nostrils-width-incr": 0.35,
            "nose-point-width-incr": 0.35, "nose-flaring-incr": 0.2, "nose-scale-depth-decr": 0.1,
            "mouth-scale-horiz-incr": 0.08, "mouth-lowerlip-volume-incr": 0.4,
            "mouth-upperlip-height-incr": 0.15,
        },
        "pestanas": "eyelashes01",
        "ojos_color": "brown",
        "cuerpo_juego": "male_generic",       # malla optimizada para el juego
        "ropa": "male_casualsuit02",
        "zapatos": "shoes02",
        # Colores lineales (los de Blender): 0.005 ya es negro; 0.02 se ve gris oscuro.
        "color_camiseta": (0.004, 0.004, 0.005),
        "pantalon_cuadros": {"fondo": (0.02, 0.02, 0.025), "lineas": (0.2, 0.2, 0.19)},
        "color_zapatos": (0.03, 0.03, 0.032),
        # Pasta rectangular negro azulado, más grande y gruesa (foto de cerca con gafas)
        "gafas": {"color": (0.006, 0.007, 0.016), "ancho": 0.062, "alto": 0.036, "grosor": 0.0062},
    },
}

RIG = "mixamo_unity"   # esqueleto compatible con Unity Humanoid y animaciones de Mixamo

# Reducción de polígonos por pieza (1 = sin reducir). Mantiene el juego ligero.
# El pelo no se reduce: son tiras finas con transparencia y al reducirlas se vuelven bloques.
REDUCCION = {"cuerpo": 0.4, "zapatos": 0.4}
CARPETA_SALIDA = os.path.join(os.getcwd(), "Arte", "Personajes")


def mpfb():
    """Importa los servicios de MPFB (están en el paquete de extensiones de Blender)."""
    import importlib
    for nombre in ("bl_ext.blender_org.mpfb", "mpfb"):
        try:
            return importlib.import_module(nombre + ".services")
        except ImportError:
            continue
    raise RuntimeError("No encuentro MPFB. ¿Está instalada la extensión?")


# ---------------------------------------------------------------------------
# Utilidades de materiales
# ---------------------------------------------------------------------------
def material_color(nombre, color, rugosidad=0.85, tela=False):
    mat = bpy.data.materials.new(nombre)
    mat.use_nodes = True
    mat.diffuse_color = (*color, 1.0)
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = rugosidad
    if tela:
        # Brillo suave en los bordes, como el algodón (solo se nota en Blender)
        bsdf.inputs["Sheen Weight"].default_value = 0.15
        bsdf.inputs["Sheen Roughness"].default_value = 0.6
        bsdf.inputs["Specular IOR Level"].default_value = 0.3
    return mat


def recortar_pelo(pelo, centro_cabeza, desde, factor, recoger=0.3):
    """Acorta el pelo: los vértices por debajo del corte se acercan a él (las puntas siguen
    finas) y se recogen hacia la cabeza para que no se abran hacia los lados."""
    corte = centro_cabeza.z + desde
    mundo, inversa = pelo.matrix_world, pelo.matrix_world.inverted()
    for v in pelo.data.vertices:
        co = mundo @ v.co
        if co.z < corte:
            profundidad = min(1.0, (corte - co.z) / 0.25)
            co.z = corte - (corte - co.z) * factor
            encoger = 1.0 - recoger * profundidad
            co.x = centro_cabeza.x + (co.x - centro_cabeza.x) * encoger
            co.y = centro_cabeza.y + (co.y - centro_cabeza.y) * encoger
            v.co = inversa @ co
    pelo.data.update()


def flequillo_lateral(pelo, centro_cabeza, lado, barrido, alargar, adelantar):
    """Peina el flequillo hacia un lado y lo alarga hacia el ojo de ese lado.
    Solo mueve el pelo de delante y por encima de los ojos; la nuca y los lados no se tocan."""
    def suave(t):
        t = max(0.0, min(1.0, t))
        return t * t * (3 - 2 * t)

    mundo, inversa = pelo.matrix_world, pelo.matrix_world.inverted()
    puntos = [mundo @ v.co for v in pelo.data.vertices]
    cima = max(p.z for p in puntos)
    ojos_z = centro_cabeza.z
    frente_y = centro_cabeza.y - 0.06            # por delante de aquí es "flequillo"
    for v, co in zip(pelo.data.vertices, puntos):
        delante = suave((frente_y - co.y) / 0.05)                    # 0 detrás, 1 en la frente
        centro = 1.0 - suave((abs(co.x) - 0.045) / 0.04)             # no tocar los mechones laterales
        altura = suave((cima - co.z) / max(cima - ojos_z, 1e-3))     # 0 en la coronilla, 1 a la altura de los ojos
        peso = delante * centro
        if peso <= 0 or co.z < ojos_z - 0.03:
            continue
        hacia_lado = suave((co.x * lado + 0.04) / 0.1)               # el lado al que cae se alarga más
        puntas = altura * altura                                     # la raíz casi no se mueve: sin huecos
        co.x += lado * barrido * puntas * peso * (0.5 + 0.5 * hacia_lado)
        co.z -= alargar * puntas * peso * (0.35 + 0.65 * hacia_lado)
        co.y -= adelantar * altura * peso                            # que quede por delante de la cara
        v.co = inversa @ co
    pelo.data.update()


def ajustar_volumen(pelo, centro_cabeza, factor):
    """Acerca el pelo a la cabeza (solo en horizontal), para que quede menos hinchado."""
    mundo, inversa = pelo.matrix_world, pelo.matrix_world.inverted()
    for v in pelo.data.vertices:
        co = mundo @ v.co
        co.x = centro_cabeza.x + (co.x - centro_cabeza.x) * factor
        co.y = centro_cabeza.y + (co.y - centro_cabeza.y) * factor
        v.co = inversa @ co
    pelo.data.update()


def quitar_brillo(obj, rugosidad):
    for slot in obj.material_slots:
        mat = slot.material
        if not mat or not mat.use_nodes:
            continue
        for nodo in mat.node_tree.nodes:
            if nodo.type == "BSDF_PRINCIPLED":
                nodo.inputs["Roughness"].default_value = rugosidad
                nodo.inputs["Specular IOR Level"].default_value = 0.25
                if nodo.inputs["Roughness"].is_linked:  # si una textura controla el brillo, se quita
                    mat.node_tree.links.remove(nodo.inputs["Roughness"].links[0])


def pintar_piel(cuerpo, centro_ojos, detalles, archivo):
    """Pinta bigote y lunares sobre la textura de la piel, localizándolos en 3D
    respecto a la punta de la nariz y pasándolos a coordenadas de textura."""
    import random
    import numpy as np

    nodo = next((n for s in cuerpo.material_slots if s.material and s.material.use_nodes
                 for n in s.material.node_tree.nodes if n.type == "TEX_IMAGE" and n.image), None)
    if nodo is None:
        return
    img = nodo.image
    ancho, alto = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(alto, ancho, 4)

    malla = cuerpo.data
    mundo = cuerpo.matrix_world
    verts = [mundo @ v.co for v in malla.vertices]
    uv = malla.uv_layers.active.data

    # Punta de la nariz: el punto más adelantado de la cara, en el centro, bajo los ojos
    nariz = min((v for v in verts if abs(v.x) < 0.015 and centro_ojos.z - 0.1 < v.z < centro_ojos.z),
                key=lambda v: v.y)

    def triangulos_uv(cara):
        esquinas = [uv[li].uv for li in cara.loop_indices]
        for i in range(1, len(esquinas) - 1):
            yield esquinas[0], esquinas[i], esquinas[i + 1]

    def rellenar(tri, color, intensidad, ruido=0.0):
        p = [(a.x * ancho, a.y * alto) for a in tri]
        x0, x1 = int(min(q[0] for q in p)), int(max(q[0] for q in p)) + 1
        y0, y1 = int(min(q[1] for q in p)), int(max(q[1] for q in p)) + 1
        (ax, ay), (bx, by), (cx, cy) = p
        den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(den) < 1e-9:
            return
        for y in range(max(0, y0), min(alto, y1)):
            for x in range(max(0, x0), min(ancho, x1)):
                w1 = ((by - cy) * (x - cx) + (cx - bx) * (y - cy)) / den
                w2 = ((cy - ay) * (x - cx) + (ax - cx) * (y - cy)) / den
                if w1 >= 0 and w2 >= 0 and w1 + w2 <= 1:
                    a = intensidad * (1 - ruido * random.random())
                    px[y, x, :3] = px[y, x, :3] * (1 - a) + np.array(color) * a

    random.seed(7)
    bigote = detalles.get("bigote")
    if bigote:
        for cara in malla.polygons:
            c = mundo @ cara.center
            # Franja entre la nariz y el labio de arriba (sin pisar el labio)
            if abs(c.x) < 0.022 and nariz.z - 0.029 < c.z < nariz.z - 0.017 and c.y < nariz.y + 0.03:
                for tri in triangulos_uv(cara):
                    rellenar(tri, bigote["color"], bigote["intensidad"], ruido=0.85)  # poco poblado

    for lunar in detalles.get("lunares", []):
        objetivo_x, objetivo_z = lunar["x"], nariz.z - lunar["bajo_nariz"]
        candidatas = [cara for cara in malla.polygons
                      if abs((mundo @ cara.center).x - objetivo_x) < 0.008
                      and abs((mundo @ cara.center).z - objetivo_z) < 0.008]
        if not candidatas:
            continue
        cara = min(candidatas, key=lambda f: (mundo @ f.center).y)   # la de la superficie de la cara
        cu = sum((uv[li].uv for li in cara.loop_indices), Vector((0, 0))) / len(cara.loop_indices)
        cx, cy, r = int(cu.x * ancho), int(cu.y * alto), lunar.get("radio_px", 3)
        for y in range(cy - r, cy + r + 1):
            for x in range(cx - r, cx + r + 1):
                d = ((x - cx) ** 2 + (y - cy) ** 2) ** 0.5
                if d <= r and 0 <= x < ancho and 0 <= y < alto:
                    a = 0.75 * (1 - d / (r + 1))
                    px[y, x, :3] = px[y, x, :3] * (1 - a) + np.array((0.12, 0.07, 0.05)) * a

    nueva = bpy.data.images.new(img.name + "_detalles", ancho, alto, alpha=True)
    nueva.pixels = px.ravel().tolist()
    nueva.filepath_raw = archivo
    nueva.file_format = "PNG"
    nueva.save()
    nodo.image = nueva


def piel_realista(cuerpo):
    """Menos brillo de plástico y algo de translucidez (se nota en Blender; Unity usa su propio material)."""
    for slot in cuerpo.material_slots:
        if not slot.material or not slot.material.use_nodes:
            continue
        for n in slot.material.node_tree.nodes:
            if n.type == "BSDF_PRINCIPLED":
                n.inputs["Roughness"].default_value = 0.55
                n.inputs["Specular IOR Level"].default_value = 0.35
                n.inputs["Subsurface Weight"].default_value = 0.12
                n.inputs["Subsurface Scale"].default_value = 0.004


def oscurecer_iris(obj, factor, archivo):
    """Oscurece solo el iris (píxeles con color) y deja el blanco del ojo como está."""
    import numpy as np
    for slot in obj.material_slots:
        mat = slot.material
        if not mat or not mat.use_nodes:
            continue
        for nodo in mat.node_tree.nodes:
            if nodo.type != "TEX_IMAGE" or nodo.image is None:
                continue
            img = nodo.image
            px = np.array(img.pixels[:], dtype=np.float32).reshape(-1, 4)
            rgb = px[:, :3]
            saturacion = rgb.max(axis=1) - rgb.min(axis=1)
            luz = rgb.mean(axis=1)
            iris = (saturacion > 0.08) & (luz < 0.45)   # el iris es más oscuro que el blanco rosado
            gris = rgb[iris].mean(axis=1, keepdims=True)
            rgb[iris] = (rgb[iris] * 0.6 + gris * 0.4) * factor
            nueva = bpy.data.images.new(img.name + "_oscuro", img.size[0], img.size[1], alpha=True)
            nueva.pixels = px.ravel().tolist()
            nueva.filepath_raw = archivo
            nueva.file_format = "PNG"
            nueva.save()
            nodo.image = nueva


def material_cuadros(nombre, fondo, lineas, archivo, tam=64, cada=16, grosor=1):
    img = bpy.data.images.new(nombre, tam, tam)
    px = []
    for y in range(tam):
        for x in range(tam):
            linea = (x % cada) < grosor or (y % cada) < grosor
            px.extend((*(lineas if linea else fondo), 1.0))
    img.pixels = px
    img.filepath_raw = archivo
    img.file_format = "PNG"
    img.save()
    mat = material_color(nombre, fondo)
    nodos = mat.node_tree.nodes
    tex = nodos.new("ShaderNodeTexImage")
    tex.image = img
    mat.node_tree.links.new(tex.outputs["Color"], nodos["Principled BSDF"].inputs["Base Color"])
    return mat


def teñir_material(obj, color, archivo):
    """Recolorea la textura (no solo el material) para que Unity también vea el color nuevo.
    Conserva la variación de brillo de los mechones y la transparencia."""
    import numpy as np
    for slot in obj.material_slots:
        mat = slot.material
        if not mat or not mat.use_nodes:
            continue
        mat.diffuse_color = (*color, 1.0)
        for nodo in mat.node_tree.nodes:
            if nodo.type != "TEX_IMAGE" or nodo.image is None:
                continue
            original = nodo.image
            if "normal" in original.name.lower():
                continue
            px = np.array(original.pixels[:], dtype=np.float32).reshape(-1, 4)
            luz = px[:, :3] @ np.array([0.299, 0.587, 0.114], dtype=np.float32)
            media = max(float(luz[px[:, 3] > 0.1].mean()) if (px[:, 3] > 0.1).any() else 0.5, 1e-3)
            relativo = np.clip(luz / media, 0.0, 3.0)
            px[:, :3] = np.clip(relativo[:, None] * np.array(color, dtype=np.float32) * 1.6, 0.0, 1.0)
            nueva = bpy.data.images.new(original.name + "_tenido", original.size[0], original.size[1], alpha=True)
            nueva.pixels = px.ravel().tolist()
            nueva.filepath_raw = archivo
            nueva.file_format = "PNG"
            nueva.save()
            nodo.image = nueva


# ---------------------------------------------------------------------------
# Ropa: separar camiseta y pantalón del conjunto y recolorearlos
# ---------------------------------------------------------------------------
def recolorear_ropa(ropa, p, nombre):
    camiseta = material_color("Camiseta", p["color_camiseta"], tela=True)
    cuadros = p["pantalon_cuadros"]
    pantalon = material_cuadros("Pantalon_cuadros", cuadros["fondo"], cuadros["lineas"],
                                os.path.join(CARPETA_SALIDA, f"{nombre}_pantalon.png"))
    bsdf = pantalon.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Sheen Weight"].default_value = 0.15
    bsdf.inputs["Specular IOR Level"].default_value = 0.3
    ropa.data.materials.clear()
    ropa.data.materials.append(camiseta)
    ropa.data.materials.append(pantalon)

    # Camiseta y pantalón son piezas sueltas dentro de la misma malla:
    # la pieza que llega más arriba es la camiseta, el resto el pantalón.
    import bmesh
    malla = ropa.data
    mundo = ropa.matrix_world
    bm = bmesh.new()
    bm.from_mesh(malla)
    bm.faces.ensure_lookup_table()
    pieza_de = {}
    piezas = []
    for inicio in bm.faces:
        if inicio.index in pieza_de:
            continue
        actual, pila = [], [inicio]
        pieza_de[inicio.index] = len(piezas)
        while pila:
            f = pila.pop()
            actual.append(f.index)
            for e in f.edges:
                for vecina in e.link_faces:
                    if vecina.index not in pieza_de:
                        pieza_de[vecina.index] = len(piezas)
                        pila.append(vecina)
        cima = max((mundo @ bm.faces[i].calc_center_median()).z for i in actual)
        piezas.append((cima, actual))
    bm.free()
    cima_camiseta = max(c for c, _ in piezas)
    caras_pantalon = set()
    for cima, caras in piezas:
        es_camiseta = cima > cima_camiseta - 0.15   # piezas que llegan hasta los hombros
        for i in caras:
            malla.polygons[i].material_index = 0 if es_camiseta else 1
            if not es_camiseta:
                caras_pantalon.add(i)

    # Cuadros más pequeños en el pantalón: amplía sus coordenadas de textura
    uv = malla.uv_layers.active
    if uv:
        for cara in malla.polygons:
            if cara.index in caras_pantalon:
                for li in cara.loop_indices:
                    uv.data[li].uv = uv.data[li].uv * 10


# ---------------------------------------------------------------------------
# Gafas: montura rectangular modelada a partir de la posición de los ojos
# ---------------------------------------------------------------------------
def crear_gafas(ojos, rig, g):
    mundo = ojos.matrix_world
    verts = [mundo @ v.co for v in ojos.data.vertices]
    izq = [v for v in verts if v.x > 0]
    der = [v for v in verts if v.x <= 0]
    centro = lambda vs: sum(vs, Vector()) / len(vs)
    c_izq, c_der = centro(izq), centro(der)
    # Cada cristal queda un poco hacia fuera del ojo, dejando sitio al puente
    separacion = max(0.0, (g["ancho"] + 0.014 - (c_izq.x - c_der.x)) / 2)
    c_izq = c_izq + Vector((separacion, 0, 0))
    c_der = c_der - Vector((separacion, 0, 0))
    frente_y = min(v.y for v in verts) - 0.012   # un poco por delante de los ojos

    import math
    montura = material_color("Gafas_montura", g["color"], rugosidad=0.25)
    cristal = material_color("Gafas_cristal", (0.5, 0.52, 0.55), rugosidad=0.08)
    bsdf_c = cristal.node_tree.nodes["Principled BSDF"]
    bsdf_c.inputs["Alpha"].default_value = 0.04          # casi invisible: que se vean los ojos
    bsdf_c.inputs["Specular IOR Level"].default_value = 0.15
    if hasattr(cristal, "surface_render_method"):
        cristal.surface_render_method = "BLENDED"
    w, h, t = g["ancho"], g["alto"], g["grosor"]
    piezas = []

    def contorno(cx, cz, n=4.0, puntos=32):
        """Rectángulo de esquinas redondeadas (superelipse), como una montura de pasta."""
        out = []
        for i in range(puntos):
            a = 2 * math.pi * i / puntos
            c, s = math.cos(a), math.sin(a)
            x = (w / 2) * math.copysign(abs(c) ** (2 / n), c)
            z = (h / 2) * math.copysign(abs(s) ** (2 / n), s)
            out.append(Vector((cx + x, frente_y, cz + z)))
        return out

    def tubo(nombre_p, puntos, cerrado):
        curva = bpy.data.curves.new(nombre_p, "CURVE")
        curva.dimensions = "3D"
        curva.bevel_depth = t / 2
        curva.bevel_resolution = 1
        spline = curva.splines.new("POLY")
        spline.points.add(len(puntos) - 1)
        for p_, co in zip(spline.points, puntos):
            p_.co = (*co, 1.0)
        spline.use_cyclic_u = cerrado
        obj = bpy.data.objects.new(nombre_p, curva)
        bpy.context.scene.collection.objects.link(obj)
        curva.materials.append(montura)
        piezas.append(obj)

    for c in (c_izq, c_der):
        borde = contorno(c.x, c.z)
        tubo("Aro", borde, True)
        # Cristal: polígono relleno justo detrás del aro
        malla = bpy.data.meshes.new("Cristal")
        vs = [Vector((v.x, v.y + t * 0.3, v.z)) for v in borde]
        malla.from_pydata(vs, [], [list(range(len(vs)))])
        obj = bpy.data.objects.new("Cristal", malla)
        bpy.context.scene.collection.objects.link(obj)
        malla.materials.append(cristal)
        piezas.append(obj)
        # Patilla: del borde exterior hacia la oreja, bajando un poco
        lado = 1 if c.x > 0 else -1
        inicio = Vector((c.x + lado * w / 2, frente_y, c.z + h * 0.3))
        tubo("Patilla", [inicio, inicio + Vector((lado * 0.006, 0.05, 0.0)), inicio + Vector((lado * 0.008, 0.105, -0.012))], False)

    # Puente: arco suave entre los dos aros
    izq_in = Vector((c_izq.x - w / 2, frente_y, c_izq.z + h * 0.2))
    der_in = Vector((c_der.x + w / 2, frente_y, c_der.z + h * 0.2))
    medio = (izq_in + der_in) / 2 + Vector((0, -0.002, 0.004))
    tubo("Puente", [izq_in, medio, der_in], False)

    bpy.ops.object.select_all(action="DESELECT")
    for obj in piezas:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = piezas[0]
    bpy.ops.object.convert(target="MESH")
    bpy.ops.object.join()
    gafas = bpy.context.active_object
    gafas.name = "Gafas"
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

    # Que sigan a la cabeza: todo el peso en el hueso de la cabeza
    hueso = next((b.name for b in rig.data.bones if b.name.lower().endswith("head")), None)
    if hueso:
        grupo = gafas.vertex_groups.new(name=hueso)
        grupo.add(list(range(len(gafas.data.vertices))), 1.0, "REPLACE")
        mod = gafas.modifiers.new("Armature", "ARMATURE")
        mod.object = rig
        gafas.parent = rig
        gafas.matrix_parent_inverse = rig.matrix_world.inverted()
    return gafas


# ---------------------------------------------------------------------------
# Creación, exportación y vistas previas
# ---------------------------------------------------------------------------
def crear_persona(nombre, p):
    s = mpfb()
    HumanService, ObjectService = s.HumanService, s.ObjectService

    bpy.ops.wm.read_homefile(use_empty=True)
    bpy.context.scene.world = bpy.data.worlds.new("Mundo")

    info = {
        "name": nombre,
        "phenotype": p["fenotipo"],
        "rig": RIG,
        "eyes": "low-poly.mhclo",
        "eyebrows": p["cejas"] + ".mhclo",
        "eyelashes": p["pestanas"] + ".mhclo",
        "teeth": "", "tongue": "",
        "hair": p["pelo"] + ".mhclo",
        "proxy": p["cuerpo_juego"] + ".proxy",
        "targets": [{"target": k, "value": v} for k, v in p.get("cara", {}).items()],
        "clothes": [p["ropa"] + ".mhclo", p["zapatos"] + ".mhclo"],
        "skin_mhmat": p["piel"] + ".mhmat",
        "skin_material_type": "MAKESKIN",
        "eyes_material_type": "MAKESKIN",
        "skin_material_settings": {},
        "eyes_material_settings": {},
        "expressions": [],
        "alternative_materials": {},
    }
    ajustes = HumanService.get_default_deserialization_settings()
    ajustes["subdiv_levels"] = 0
    basemesh = HumanService.deserialize_from_dict(info, ajustes)

    rig = ObjectService.find_object_of_type_amongst_nearest_relatives(basemesh, "Skeleton")
    hijos = [o for o in bpy.data.objects if o.type == "MESH" and o is not basemesh]

    def buscar(texto):
        return next((o for o in hijos if texto.lower() in o.name.lower()), None)

    ropa = buscar(p["ropa"])
    if ropa:
        recolorear_ropa(ropa, p, nombre)
    pelo = buscar(p["pelo"])
    if pelo and p.get("color_pelo"):
        teñir_material(pelo, p["color_pelo"], os.path.join(CARPETA_SALIDA, f"{nombre}_pelo.png"))

    zapatos = buscar(p["zapatos"])
    if zapatos and p.get("color_zapatos"):
        teñir_material(zapatos, p["color_zapatos"], os.path.join(CARPETA_SALIDA, f"{nombre}_zapatos.png"))

    cejas = buscar(p["cejas"])
    if cejas and p.get("color_cejas"):
        teñir_material(cejas, p["color_cejas"], os.path.join(CARPETA_SALIDA, f"{nombre}_cejas.png"))

    ojos = buscar("low-poly")
    if pelo and p.get("rugosidad_pelo"):
        quitar_brillo(pelo, p["rugosidad_pelo"])
    centro_cabeza = None
    if ojos:
        centro_ojos = sum((ojos.matrix_world @ v.co for v in ojos.data.vertices), Vector()) / len(ojos.data.vertices)
        centro_cabeza = Vector((0.0, centro_ojos.y + 0.09, centro_ojos.z))  # el centro del cráneo está detrás de los ojos
    if pelo and centro_cabeza and p.get("volumen_pelo", 1) != 1:
        ajustar_volumen(pelo, centro_cabeza, p["volumen_pelo"])
    if pelo and centro_cabeza and p.get("recorte_pelo"):
        r = p["recorte_pelo"]
        recortar_pelo(pelo, centro_cabeza, r["desde"], r["factor"], r.get("recoger", 0.3))
        if p.get("flequillo"):
            f = p["flequillo"]
            flequillo_lateral(pelo, centro_cabeza, f["lado"], f["barrido"], f["alargar"], f["adelantar"])
    cuerpo = buscar(p["cuerpo_juego"])
    if cuerpo:
        piel_realista(cuerpo)
        if ojos and p.get("detalles_piel"):
            pintar_piel(cuerpo, centro_ojos, p["detalles_piel"], os.path.join(CARPETA_SALIDA, f"{nombre}_piel.png"))
    if ojos and p.get("oscurecer_iris"):
        oscurecer_iris(ojos, p["oscurecer_iris"], os.path.join(CARPETA_SALIDA, f"{nombre}_ojos.png"))
    if ojos and rig and p.get("gafas"):
        crear_gafas(ojos, rig, p["gafas"])

    for clave, obj in (("cuerpo", buscar(p["cuerpo_juego"])), ("pelo", pelo), ("zapatos", buscar(p["zapatos"]))):
        if obj and REDUCCION.get(clave, 1) < 1:
            mod = obj.modifiers.new("Reducir", "DECIMATE")
            mod.ratio = REDUCCION[clave]
            # Antes del esqueleto, para que la deformación use la malla ya reducida
            armaduras = [i for i, m in enumerate(obj.modifiers) if m.type == "ARMATURE"]
            if armaduras:
                obj.modifiers.move(obj.modifiers.find("Reducir"), armaduras[0])

    return basemesh, rig


def exportar(nombre, basemesh, rig):
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    for obj in bpy.data.objects:
        if obj.type == "MESH" and obj is not basemesh:
            obj.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(CARPETA_SALIDA, f"{nombre}.fbx"),
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        use_armature_deform_only=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=False,
        path_mode="COPY",
        embed_textures=True,
    )


def vistas_previas(nombre, basemesh):
    escena = bpy.context.scene
    escena.render.engine = "BLENDER_WORKBENCH"
    escena.view_settings.view_transform = "Standard"
    escena.display.shading.light = "STUDIO"
    escena.display.shading.color_type = "TEXTURE"
    escena.display.shading.show_shadows = True
    escena.render.resolution_x = 900
    escena.render.resolution_y = 1100
    escena.world.color = (0.82, 0.84, 0.88)
    basemesh.hide_render = True

    altura = max((o.matrix_world @ Vector(c)).z for o in bpy.data.objects if o.type == "MESH" and o is not basemesh
                 for c in o.bound_box)
    vistas = {
        "frente": ((0, -4.6, altura * 0.55), (0, 0, altura * 0.52), 50),
        "34": ((2.6, -3.8, altura * 0.62), (0, 0, altura * 0.5), 50),
        "cara": ((0.35, -1.05, altura * 0.93), (0, 0, altura * 0.92), 70),
    }
    cam_data = bpy.data.cameras.new("Camara")
    cam = bpy.data.objects.new("Camara", cam_data)
    escena.collection.objects.link(cam)
    escena.camera = cam
    for sufijo, (pos, mira, lente) in vistas.items():
        cam.location = pos
        cam.rotation_euler = (Vector(mira) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
        cam_data.lens = lente
        escena.render.filepath = os.path.join(CARPETA_SALIDA, f"{nombre}_{sufijo}.png")
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)
    basemesh.hide_render = False


def main():
    argumentos = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    nombres = argumentos or list(PERSONAS)
    os.makedirs(CARPETA_SALIDA, exist_ok=True)
    for nombre in nombres:
        p = PERSONAS[nombre]
        basemesh, rig = crear_persona(nombre, p)
        exportar(nombre, basemesh, rig)
        vistas_previas(nombre, basemesh)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(CARPETA_SALIDA, f"{nombre}.blend"))
        # Triángulos reales del FBX: con los modificadores aplicados (ropa que tapa, reducción)
        grafo = bpy.context.evaluated_depsgraph_get()
        total = 0
        for o in bpy.data.objects:
            if o.type == "MESH" and o is not basemesh:
                malla = o.evaluated_get(grafo).to_mesh()
                tris = sum(len(f.vertices) - 2 for f in malla.polygons)
                o.evaluated_get(grafo).to_mesh_clear()
                total += tris
                print(f"[mpfb]   {o.name}: {tris}")
        print(f"[mpfb] {nombre}: {total} triángulos en total")


main()
