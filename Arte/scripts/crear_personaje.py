"""
Crea los personajes del juego en Blender: estilo low-poly cabezón, sentados
como si condujeran un kart (manos al volante).

Uso (desde la carpeta JUEGO):
    blender --background --python Arte/scripts/crear_personaje.py

Por cada entrada de PERSONAJES genera:
    Arte/Personajes/<Nombre>.blend   -> para retocarlo a mano en Blender
    Arte/Personajes/<Nombre>.fbx     -> para importarlo en Unity (con la textura incluida)
    Arte/Personajes/<Nombre>.png     -> vista previa

Para añadir a alguien del equipo: copia un bloque, cambia el nombre, los
colores y las opciones, y vuelve a ejecutar el script. Las opciones que no
pongas usan el valor de OPCIONES_POR_DEFECTO.
El frente del personaje mira hacia -Y (la vista frontal de Blender).
"""

import math
import os

import bmesh
import bpy
from mathutils import Vector

# ---------------------------------------------------------------------------
# Personajes. Colores en RGB de 0 a 1.
# ---------------------------------------------------------------------------
OPCIONES_POR_DEFECTO = {
    "piel": (0.87, 0.68, 0.55),
    "pelo": (0.20, 0.13, 0.08),
    "camiseta": (0.20, 0.45, 0.95),   # prenda de arriba (o sudadera)
    "cuadros": None,                  # color de las líneas si la prenda es de cuadros
    "camiseta_interior": None,        # color de lo que se ve debajo si va abierta
    "pantalon": (0.15, 0.15, 0.20),
    "zapatos": (0.90, 0.90, 0.90),
    "suela": None,                    # color de la suela si es distinta
    "peinado": "corto",               # "corto", "largo" o "calvo"
    "capucha": False,
    "barba": False,
    "cejas": False,
    "gafas": False,
    "gorra": False,
}

PERSONAJES = [
    {
        "nombre": "Base",
    },
    {
        # Sacado de una foto: capucha puesta, sudadera de cuadros abierta,
        # camiseta verde, barba corta y zapatillas con suela blanca.
        "nombre": "Personaje_1",
        "piel": (0.86, 0.68, 0.58),
        "pelo": (0.12, 0.08, 0.06),
        "camiseta": (0.07, 0.07, 0.07),
        "cuadros": (0.36, 0.35, 0.32),
        "camiseta_interior": (0.12, 0.55, 0.22),
        "pantalon": (0.13, 0.15, 0.20),
        "zapatos": (0.22, 0.20, 0.19),
        "suela": (0.92, 0.92, 0.90),
        "capucha": True,
        "barba": True,
        "cejas": True,
    },
]

CARPETA_SALIDA = os.path.join(os.getcwd(), "Arte", "Personajes")

# Proporciones (metros). La cabeza grande da el aire de caricatura.
RADIO_CABEZA = 0.30
ALTURA_CABEZA = 0.85


# ---------------------------------------------------------------------------
# Utilidades
# ---------------------------------------------------------------------------
def limpiar_escena():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    for coleccion in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights, bpy.data.images):
        for item in list(coleccion):
            if item.users == 0 or coleccion is not bpy.data.images:
                coleccion.remove(item)


def material(nombre, color):
    mat = bpy.data.materials.new(nombre)
    mat.diffuse_color = (*color, 1.0)  # color en la vista sólida y en el render rápido
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*color, 1.0)
        bsdf.inputs["Roughness"].default_value = 0.8
    return mat


def material_cuadros(nombre, fondo, lineas, archivo):
    """Tela de cuadros: una textura pequeña de píxeles nítidos que se repite."""
    tam = 32
    img = bpy.data.images.new(nombre, tam, tam)
    px = []
    for y in range(tam):
        for x in range(tam):
            en_x = (x % 16) < 6
            en_y = (y % 16) < 6
            if en_x and en_y:
                c = tuple(min(1.0, v * 1.35) for v in lineas)   # cruce: más claro
            elif en_x or en_y:
                c = lineas
            else:
                c = fondo
            px.extend((*c, 1.0))
    img.pixels = px
    img.filepath_raw = archivo
    img.file_format = "PNG"
    img.save()

    mat = material(nombre, fondo)
    nodos = mat.node_tree.nodes
    tex = nodos.new("ShaderNodeTexImage")
    tex.image = img
    tex.interpolation = "Closest"
    mat.node_tree.links.new(tex.outputs["Color"], nodos["Principled BSDF"].inputs["Base Color"])
    return mat


def asignar(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)


def escalar_uv(obj, factor):
    for capa in obj.data.uv_layers:
        for d in capa.data:
            d.uv = d.uv * factor


def cilindro_entre(nombre, a, b, radio, mat, lados=8):
    a, b = Vector(a), Vector(b)
    eje = b - a
    bpy.ops.mesh.primitive_cylinder_add(vertices=lados, radius=radio, depth=eje.length, location=(a + b) / 2)
    obj = bpy.context.active_object
    obj.name = nombre
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = eje.to_track_quat("Z", "Y")
    asignar(obj, mat)
    return obj


def esfera(nombre, centro, radio, mat, seg=12, anillos=8):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=anillos, radius=radio, location=centro)
    obj = bpy.context.active_object
    obj.name = nombre
    asignar(obj, mat)
    return obj


def caja(nombre, centro, medidas, mat, giro=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=centro, rotation=giro)
    obj = bpy.context.active_object
    obj.name = nombre
    obj.scale = medidas
    asignar(obj, mat)
    return obj


def borrar_vertices(obj, condicion):
    """Borra los vértices (en coordenadas locales) que cumplen la condición."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if condicion(v.co)], context="VERTS")
    bm.to_mesh(obj.data)
    bm.free()


# ---------------------------------------------------------------------------
# Partes del cuerpo
# ---------------------------------------------------------------------------
def crear_cuerpo(p, mats):
    partes = []
    ropa = mats["camiseta"]

    # Tronco: un poco más estrecho arriba
    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.2, depth=0.45, location=(0, 0, 0.35))
    tronco = bpy.context.active_object
    tronco.name = "Tronco"
    for v in tronco.data.vertices:
        if v.co.z > 0:
            v.co.x *= 0.85
            v.co.y *= 0.8
    asignar(tronco, ropa)
    escalar_uv(tronco, 3)
    partes.append(tronco)

    # Prenda abierta: se ve la camiseta de debajo
    if p["camiseta_interior"]:
        partes.append(caja("Camiseta_interior", (0, -0.165, 0.38), (0.16, 0.05, 0.36), mats["interior"]))

    # Cadera y piernas estiradas hacia delante (posición de conducir)
    partes.append(caja("Cadera", (0, -0.02, 0.1), (0.38, 0.3, 0.16), mats["pantalon"]))
    for lado in (-1, 1):
        x = 0.1 * lado
        partes.append(cilindro_entre(f"Pierna_{lado}", (x, -0.05, 0.1), (x, -0.62, 0.08), 0.08, mats["pantalon"]))
        partes.append(caja(f"Zapato_{lado}", (x, -0.68, 0.11), (0.13, 0.16, 0.12), mats["zapatos"]))
        if p["suela"]:
            partes.append(caja(f"Suela_{lado}", (x, -0.68, 0.04), (0.14, 0.17, 0.035), mats["suela"]))

    # Brazos: del hombro a las manos, que agarran el volante
    for lado in (-1, 1):
        hombro = (0.24 * lado, 0.0, 0.52)
        codo = (0.27 * lado, -0.2, 0.38)
        mano = (0.17 * lado, -0.42, 0.42)
        brazo = cilindro_entre(f"Brazo_{lado}", hombro, codo, 0.06, ropa)
        escalar_uv(brazo, 2)
        partes.append(brazo)
        # Con manga larga (sudadera de cuadros o capucha), el antebrazo también va tapado
        manga_larga = p["capucha"] or p["cuadros"]
        antebrazo = cilindro_entre(f"Antebrazo_{lado}", codo, mano, 0.055, ropa if manga_larga else mats["piel"])
        if manga_larga:
            escalar_uv(antebrazo, 2)
        partes.append(antebrazo)
        partes.append(esfera(f"Mano_{lado}", mano, 0.065, mats["piel"], seg=8, anillos=6))
    return partes


def crear_cabeza(p, mats):
    partes = []
    z = ALTURA_CABEZA
    partes.append(esfera("Cabeza", (0, 0, z), RADIO_CABEZA, mats["piel"]))

    # Ojos
    for lado in (-1, 1):
        partes.append(esfera(f"Ojo_{lado}", (0.1 * lado, -0.275, z + 0.02), 0.045, mats["ojos"], seg=8, anillos=6))

    # Cejas gruesas, un poco inclinadas hacia fuera
    if p["cejas"]:
        for lado in (-1, 1):
            partes.append(caja(f"Ceja_{lado}", (0.1 * lado, -0.27, z + 0.1), (0.1, 0.03, 0.025), mats["pelo"],
                               giro=(0, 0.18 * lado, 0)))

    # Barba: una capa sobre la mandíbula, desde las orejas hasta la barbilla
    if p["barba"]:
        barba = esfera("Barba", (0, -0.01, z), RADIO_CABEZA * 1.04, mats["pelo"])
        def sin_barba(co):
            patillas = abs(co.x) > 0.2 and co.z < 0.05   # sube por los lados hasta las orejas
            return co.y > 0.1 or (co.z > -0.06 and not patillas)

        borrar_vertices(barba, sin_barba)
        partes.append(barba)
        partes.append(caja("Bigote", (0, -0.29, z - 0.07), (0.12, 0.03, 0.025), mats["pelo"]))

    # Pelo: una esfera algo mayor a la que se le quita la parte de la cara
    if p["peinado"] != "calvo":
        pelo = esfera("Pelo", (0, 0.02, z + 0.03), RADIO_CABEZA * 1.08, mats["pelo"])
        bajo_nuca = -0.32 if p["peinado"] == "largo" else -0.12

        def quitar(co):
            cara = co.y < -0.05 and co.z < 0.10      # deja libre la frente y la cara
            debajo = co.z < bajo_nuca                 # hasta dónde cae por detrás
            lados = co.z < 0.0 and co.y < 0.08        # despeja las mejillas
            return cara or debajo or lados

        borrar_vertices(pelo, quitar)
        partes.append(pelo)

    # Capucha puesta: rodea la cabeza dejando la cara al aire y cae hasta los hombros
    if p["capucha"]:
        capucha = esfera("Capucha", (0, 0.04, z + 0.02), RADIO_CABEZA * 1.22, mats["camiseta"], seg=14, anillos=9)

        def hueco(co):
            cara = co.y < -0.12 and co.z < 0.2 and abs(co.x) < 0.27
            debajo = co.z < -0.36
            return cara or debajo

        borrar_vertices(capucha, hueco)
        escalar_uv(capucha, 3)
        partes.append(capucha)

    if p["gafas"]:
        for lado in (-1, 1):
            bpy.ops.mesh.primitive_torus_add(major_radius=0.07, minor_radius=0.012, major_segments=12, minor_segments=4,
                                             location=(0.1 * lado, -0.3, z + 0.02), rotation=(math.pi / 2, 0, 0))
            aro = bpy.context.active_object
            aro.name = f"Gafas_{lado}"
            asignar(aro, mats["gafas"])
            partes.append(aro)
        partes.append(caja("Puente_gafas", (0, -0.31, z + 0.03), (0.07, 0.02, 0.02), mats["gafas"]))

    if p["gorra"]:
        gorra = esfera("Gorra", (0, 0.0, z + 0.06), RADIO_CABEZA * 1.12, mats["camiseta"])
        borrar_vertices(gorra, lambda co: co.z < 0.08)
        partes.append(gorra)
        partes.append(caja("Visera", (0, -0.3, z + 0.14), (0.3, 0.22, 0.03), mats["camiseta"]))
    return partes


# ---------------------------------------------------------------------------
# Montaje, exportación y vista previa
# ---------------------------------------------------------------------------
def crear_personaje(p):
    limpiar_escena()
    nombre = p["nombre"]
    if p["cuadros"]:
        textura = os.path.join(CARPETA_SALIDA, f"{nombre}_cuadros.png")
        prenda = material_cuadros("Ropa_cuadros", p["camiseta"], p["cuadros"], textura)
    else:
        prenda = material("Camiseta", p["camiseta"])

    mats = {
        "piel": material("Piel", p["piel"]),
        "pelo": material("Pelo", p["pelo"]),
        "camiseta": prenda,
        "interior": material("Camiseta_interior", p["camiseta_interior"] or p["camiseta"]),
        "pantalon": material("Pantalon", p["pantalon"]),
        "zapatos": material("Zapatos", p["zapatos"]),
        "suela": material("Suela", p["suela"] or p["zapatos"]),
        "ojos": material("Ojos", (0.03, 0.03, 0.03)),
        "gafas": material("Gafas", (0.05, 0.05, 0.05)),
    }

    partes = crear_cuerpo(p, mats) + crear_cabeza(p, mats)

    # Un solo objeto con varios materiales: más simple de manejar en Unity
    bpy.ops.object.select_all(action="DESELECT")
    for obj in partes:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = partes[0]
    bpy.ops.object.join()
    personaje = bpy.context.active_object
    personaje.name = nombre
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.ops.object.shade_flat()

    # Origen en el asiento (punto más bajo, centrado)
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    return personaje


def exportar(personaje, nombre):
    bpy.ops.object.select_all(action="DESELECT")
    personaje.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(CARPETA_SALIDA, f"{nombre}.fbx"),
        use_selection=True,
        object_types={"MESH", "ARMATURE"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        mesh_smooth_type="FACE",
        path_mode="COPY",
        embed_textures=True,
    )


def vista_previa(nombre, archivo_png, posicion_camara):
    escena = bpy.context.scene
    cam_data = bpy.data.cameras.new("Camara")
    cam = bpy.data.objects.new("Camara", cam_data)
    escena.collection.objects.link(cam)
    cam.location = posicion_camara
    direccion = Vector((0, -0.15, 0.5)) - cam.location
    cam.rotation_euler = direccion.to_track_quat("-Z", "Y").to_euler()
    cam_data.lens = 50
    escena.camera = cam

    escena.render.engine = "BLENDER_WORKBENCH"
    escena.view_settings.view_transform = "Standard"  # colores tal cual, sin desaturar
    escena.display.shading.light = "STUDIO"
    escena.display.shading.color_type = "TEXTURE"     # usa la textura si la hay, si no el color
    escena.display.shading.show_shadows = True
    escena.display.shading.show_object_outline = True
    escena.render.resolution_x = 800
    escena.render.resolution_y = 800
    escena.world.color = (0.82, 0.84, 0.88)
    escena.render.filepath = archivo_png
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)  # la cámara no se guarda en el .blend


def main():
    os.makedirs(CARPETA_SALIDA, exist_ok=True)
    if bpy.context.scene.world is None:
        bpy.context.scene.world = bpy.data.worlds.new("Mundo")
    for datos in PERSONAJES:
        p = {**OPCIONES_POR_DEFECTO, **datos}
        nombre = p["nombre"]
        personaje = crear_personaje(p)
        exportar(personaje, nombre)
        vista_previa(nombre, os.path.join(CARPETA_SALIDA, f"{nombre}.png"), (1.7, -2.3, 1.35))
        vista_previa(nombre, os.path.join(CARPETA_SALIDA, f"{nombre}_frente.png"), (0.0, -2.9, 0.95))
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(CARPETA_SALIDA, f"{nombre}.blend"))
        print(f"[personajes] {nombre}: {len(personaje.data.polygons)} caras -> {CARPETA_SALIDA}")


main()
