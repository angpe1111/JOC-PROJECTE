"""Furgoneta del proveedor y carretilla elevadora para el muelle.

Se modelan en coordenadas de Unity: X = x, Y de Blender = z de Unity (hacia delante), Z = altura.
El origen es el suelo en el centro del vehículo, igual que el "Cuerpo" de la furgoneta y la "Carretilla
elevadora" de CreadorEscena. Los materiales se llaman Veh_* y su color está en CreadorEscena
(materialesEscenario). La furgoneta va sin puertas de atrás: las pone el juego (abiertas o cerradas).

Uso: blender --background --python vehiculos.py
Guarda Arte/Escenario/vehiculos.blend y exporta Escenario/Furgoneta.fbx y Escenario/Carretilla.fbx.
"""
import math
import os
import bpy
import bmesh

AQUI = os.path.dirname(os.path.abspath(__file__))
ARTE = os.path.normpath(os.path.join(AQUI, ".."))
UNITY = os.path.normpath(os.path.join(AQUI, "..", "..", "TallerInformatico", "Assets", "_Juego", "Escenario"))

COLORES = {   # solo para ver el .blend; en Unity manda CreadorEscena
    "Veh_Blanco": (0.93, 0.93, 0.95), "Veh_Azul": (0.12, 0.35, 0.7), "Veh_Cristal": (0.12, 0.16, 0.2),
    "Veh_Negro": (0.06, 0.06, 0.07), "Veh_GrisOscuro": (0.18, 0.19, 0.21), "Veh_Llanta": (0.62, 0.64, 0.68),
    "Veh_Faro": (1.0, 0.96, 0.85), "Veh_Piloto": (0.9, 0.1, 0.08), "Veh_Interior": (0.32, 0.33, 0.35),
    "Veh_Amarillo": (0.96, 0.72, 0.1), "Veh_Naranja": (1.0, 0.5, 0.05), "Veh_Peligro": (0.9, 0.7, 0.1),
    "Veh_Metal": (0.45, 0.47, 0.5),
}


def material(nombre):
    m = bpy.data.materials.get(nombre)
    if not m:
        m = bpy.data.materials.new(nombre)
        m.diffuse_color = (*COLORES[nombre], 1)
    return m


def limpiar():
    bpy.ops.wm.read_factory_settings(use_empty=True)


coleccion = {}


def poner(o, mat, grupo, bisel=0.0):
    o.data.materials.clear()
    o.data.materials.append(material(mat))
    if bisel > 0:
        b = o.modifiers.new("bisel", "BEVEL")
        b.width = bisel
        b.segments = 2
        b.limit_method = "ANGLE"
    coleccion.setdefault(grupo, []).append(o)
    return o


def caja(nombre, centro, tam, mat, grupo, bisel=0.0, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=centro, rotation=rot)
    o = bpy.context.active_object
    o.name = nombre
    o.scale = tam
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return poner(o, mat, grupo, bisel)


def cilindro(nombre, centro, radio, largo, mat, grupo, eje="X", lados=24, bisel=0.0):
    rot = {"X": (0, math.pi / 2, 0), "Y": (math.pi / 2, 0, 0), "Z": (0, 0, 0)}[eje]
    bpy.ops.mesh.primitive_cylinder_add(vertices=lados, radius=radio, depth=largo, location=centro, rotation=rot)
    o = bpy.context.active_object
    o.name = nombre
    return poner(o, mat, grupo, bisel)


def perfil(nombre, puntos_yz, x0, x1, mat, grupo, bisel=0.0):
    """Sólido de perfil lateral (y, z) extruido de x0 a x1."""
    me = bpy.data.meshes.new(nombre)
    bm = bmesh.new()
    a = [bm.verts.new((x0, y, z)) for y, z in puntos_yz]
    b = [bm.verts.new((x1, y, z)) for y, z in puntos_yz]
    n = len(puntos_yz)
    bm.faces.new(a[::-1])
    bm.faces.new(b)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((a[i], a[j], b[j], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(nombre, me)
    bpy.context.collection.objects.link(o)
    return poner(o, mat, grupo, bisel)


def placa(nombre, esquinas, mat, grupo, grosor=0.012):
    me = bpy.data.meshes.new(nombre)
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in esquinas]
    bm.faces.new(vs)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(nombre, me)
    bpy.context.collection.objects.link(o)
    s = o.modifiers.new("grosor", "SOLIDIFY")
    s.thickness = grosor
    return poner(o, mat, grupo)


def rueda(grupo, x, y, r, ancho):
    lado = 1 if x > 0 else -1
    cilindro("Neumático", (x, y, r), r, ancho, "Veh_Negro", grupo, bisel=0.03)
    cilindro("Llanta", (x + lado * ancho * 0.08, y, r), r * 0.58, ancho * 0.9, "Veh_Llanta", grupo, lados=16)
    cilindro("Buje", (x + lado * ancho * 0.12, y, r), r * 0.18, ancho * 0.92, "Veh_GrisOscuro", grupo, lados=10)


# ===================================================================== furgoneta
def furgoneta():
    g = "Furgoneta"
    W = 0.92                       # media anchura
    suelo, techo = 0.5, 2.08
    # cabina: perfil con morro y parabrisas inclinado
    cab = [(0.72, 0.38), (0.72, techo), (0.98, techo), (1.42, 1.42), (1.74, 1.2), (1.8, 0.5), (1.72, 0.36)]
    perfil("Cabina", cab, -W, W, "Veh_Blanco", g, bisel=0.05)
    # caja de carga hueca (abierta por detrás: se ven las cajas con las puertas abiertas)
    caja("Piso de carga", (0, -0.54, 0.44), (2 * W, 2.52, 0.14), "Veh_Blanco", g, 0.02)
    caja("Piso interior", (0, -0.55, 0.515), (2 * W - 0.12, 2.48, 0.01), "Veh_Interior", g)
    for s in (-1, 1):
        caja("Lateral", (s * (W - 0.03), -0.54, (suelo + techo) / 2), (0.06, 2.52, techo - suelo + 0.02), "Veh_Blanco", g, 0.025)
        caja("Lateral interior", (s * (W - 0.065), -0.55, (suelo + techo) / 2), (0.01, 2.46, techo - suelo - 0.05), "Veh_Interior", g)
        caja("Marco trasero", (s * (W - 0.06), -1.79, (suelo + techo) / 2), (0.12, 0.04, techo - suelo), "Veh_GrisOscuro", g)
    caja("Techo de carga", (0, -0.54, techo - 0.03), (2 * W, 2.52, 0.06), "Veh_Blanco", g, 0.025)
    caja("Techo interior", (0, -0.55, techo - 0.065), (2 * W - 0.12, 2.46, 0.01), "Veh_Interior", g)
    caja("Mampara", (0, 0.68, (suelo + techo) / 2), (2 * W - 0.1, 0.04, techo - suelo), "Veh_Interior", g)
    caja("Marco superior", (0, -1.79, techo - 0.06), (2 * W, 0.04, 0.12), "Veh_GrisOscuro", g)
    caja("Umbral", (0, -1.79, 0.46), (2 * W, 0.05, 0.12), "Veh_GrisOscuro", g)
    # cristales (un pelo por fuera de la carrocería)
    placa("Parabrisas", [(-0.8, 1.0, 2.03), (0.8, 1.0, 2.03), (0.8, 1.41, 1.47), (-0.8, 1.41, 1.47)], "Veh_Cristal", g)
    for s in (-1, 1):
        x = s * (W + 0.004)
        placa("Ventanilla", [(x, 0.8, 1.45), (x, 1.32, 1.45), (x, 0.97, 1.98), (x, 0.8, 1.98)], "Veh_Cristal", g)
        caja("Retrovisor", (s * (W + 0.1), 1.25, 1.55), (0.06, 0.1, 0.18), "Veh_Negro", g, 0.02)
        caja("Brazo retrovisor", (s * (W + 0.05), 1.27, 1.5), (0.1, 0.03, 0.03), "Veh_Negro", g)
        # franja azul y rótulo
        caja("Franja", (s * (W + 0.002), -0.3, 1.02), (0.01, 2.9, 0.16), "Veh_Azul", g)
        caja("Franja fina", (s * (W + 0.002), -0.3, 1.16), (0.01, 2.9, 0.03), "Veh_Azul", g)
        caja("Logo", (s * (W + 0.003), -0.55, 1.55), (0.01, 0.5, 0.5), "Veh_Azul", g, 0.0)
        caja("Logo caja", (s * (W + 0.006), -0.55, 1.55), (0.01, 0.3, 0.26), "Veh_Blanco", g)
        caja("Logo tapa", (s * (W + 0.008), -0.55, 1.63), (0.01, 0.32, 0.05), "Veh_Amarillo", g)
        # pasos de rueda y pilotos
        for y in (-1.25, 1.2):
            cilindro("Paso de rueda", (s * W, y, 0.38), 0.42, 0.04, "Veh_GrisOscuro", g, lados=20)
        caja("Piloto", (s * (W - 0.08), -1.82, 0.95), (0.12, 0.04, 0.38), "Veh_Piloto", g, 0.01)
        caja("Faro", (s * 0.62, 1.79, 1.02), (0.36, 0.05, 0.14), "Veh_Faro", g, 0.02)
        caja("Intermitente", (s * 0.86, 1.775, 1.02), (0.08, 0.05, 0.1), "Veh_Naranja", g, 0.01)
        caja("Manilla", (s * (W + 0.01), 0.85, 1.32), (0.02, 0.14, 0.03), "Veh_GrisOscuro", g)
    caja("Parachoques delantero", (0, 1.79, 0.48), (2 * W + 0.04, 0.12, 0.22), "Veh_GrisOscuro", g, 0.03)
    caja("Rejilla", (0, 1.8, 0.83), (0.8, 0.04, 0.22), "Veh_Negro", g, 0.01)
    caja("Matrícula delantera", (0, 1.86, 0.48), (0.46, 0.01, 0.11), "Veh_Blanco", g)
    caja("Parachoques trasero", (0, -1.86, 0.4), (2 * W + 0.02, 0.1, 0.16), "Veh_GrisOscuro", g, 0.03)
    caja("Escalón", (0, -1.94, 0.3), (0.9, 0.16, 0.05), "Veh_Metal", g, 0.01)
    caja("Bajos", (0, 0, 0.3), (2 * W - 0.25, 3.4, 0.14), "Veh_Negro", g)
    caja("Luz de techo", (0, 0.85, techo + 0.03), (0.5, 0.12, 0.06), "Veh_Naranja", g, 0.02)
    for x in (-0.93, 0.93):
        for y in (-1.25, 1.2):
            rueda(g, x, y, 0.34, 0.22)


# ===================================================================== carretilla
def carretilla():
    g = "Carretilla"
    # chasis amarillo con capó y contrapeso gris detrás
    perfil("Chasis", [(-0.72, 0.22), (-0.72, 0.98), (0.2, 0.98), (0.45, 0.82), (0.5, 0.22)], -0.48, 0.48, "Veh_Amarillo", g, 0.05)
    perfil("Contrapeso", [(-1.12, 0.18), (-1.14, 0.9), (-1.04, 1.06), (-0.7, 1.06), (-0.7, 0.18)], -0.5, 0.5, "Veh_GrisOscuro", g, 0.06)
    caja("Franja de peligro", (0, -1.145, 0.55), (0.9, 0.02, 0.22), "Veh_Peligro", g)
    caja("Peldaño", (0.5, 0.05, 0.3), (0.06, 0.4, 0.04), "Veh_Metal", g)
    caja("Peldaño", (-0.5, 0.05, 0.3), (0.06, 0.4, 0.04), "Veh_Metal", g)
    # asiento y volante
    caja("Asiento", (0, -0.35, 1.05), (0.46, 0.42, 0.12), "Veh_Negro", g, 0.04)
    caja("Respaldo", (0, -0.57, 1.3), (0.46, 0.1, 0.44), "Veh_Negro", g, 0.04, rot=(-0.15, 0, 0))
    cilindro("Columna", (0, 0.17, 1.17), 0.035, 0.48, "Veh_GrisOscuro", g, eje="Y", lados=10)
    bpy.context.active_object.rotation_euler = (math.radians(30), 0, 0)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.15, minor_radius=0.02, location=(0, 0.06, 1.38), rotation=(math.radians(30), 0, 0))
    o = bpy.context.active_object; o.name = "Volante"; poner(o, "Veh_Negro", g)
    caja("Palancas", (0.18, 0.28, 1.08), (0.1, 0.06, 0.18), "Veh_Negro", g, 0.01)
    # cabina de protección
    for x in (-0.44, 0.44):
        for y in (-0.82, 0.36):
            caja("Poste", (x, y, 1.6), (0.07, 0.07, 1.25), "Veh_Negro", g, 0.015)
    caja("Techo marco", (0, -0.23, 2.24), (0.95, 1.3, 0.05), "Veh_Negro", g, 0.015)
    caja("Hueco techo", (0, -0.23, 2.245), (0.8, 1.15, 0.06), "Veh_GrisOscuro", g)
    for y in (-0.5, -0.23, 0.04):
        caja("Lama techo", (0, y, 2.27), (0.8, 0.05, 0.03), "Veh_Negro", g)
    cilindro("Rotativo", (0, -0.75, 2.33), 0.07, 0.12, "Veh_Naranja", g, eje="Z", lados=14)
    for x in (-0.44, 0.44):
        caja("Foco", (x, 0.42, 2.08), (0.1, 0.06, 0.08), "Veh_Faro", g, 0.01)
    # mástil, cilindro y horquillas
    for x in (-0.3, 0.3):
        caja("Mástil", (x, 0.62, 1.2), (0.09, 0.12, 2.2), "Veh_Metal", g, 0.01)
        caja("Riel interior", (x * 0.8, 0.68, 1.15), (0.05, 0.06, 2.1), "Veh_GrisOscuro", g)
    caja("Travesaño", (0, 0.62, 2.27), (0.7, 0.1, 0.08), "Veh_Metal", g, 0.01)
    caja("Travesaño bajo", (0, 0.62, 0.35), (0.7, 0.1, 0.08), "Veh_Metal", g, 0.01)
    cilindro("Cilindro hidráulico", (0, 0.58, 1.0), 0.045, 1.6, "Veh_Llanta", g, eje="Z", lados=12)
    caja("Tablero portahorquillas", (0, 0.74, 0.38), (0.92, 0.05, 0.42), "Veh_GrisOscuro", g, 0.01)
    for x in (-0.44, -0.22, 0, 0.22, 0.44):
        caja("Rejilla de carga", (x, 0.745, 0.95), (0.04, 0.04, 0.72), "Veh_GrisOscuro", g)
    caja("Rejilla de carga arriba", (0, 0.745, 1.3), (0.92, 0.04, 0.04), "Veh_GrisOscuro", g)
    for x in (-0.27, 0.27):
        caja("Horquilla", (x, 1.2, 0.06), (0.11, 0.95, 0.05), "Veh_Metal", g, 0.008)
        caja("Talón horquilla", (x, 0.77, 0.32), (0.11, 0.05, 0.56), "Veh_Metal", g, 0.008)
    # ruedas: grandes delante, pequeñas detrás
    for x in (-0.44, 0.44):
        rueda(g, x, 0.32, 0.29, 0.24)
        rueda(g, x, -0.82, 0.24, 0.2)
        caja("Guardabarros", (x, 0.32, 0.6), (0.26, 0.62, 0.04), "Veh_Negro", g, 0.015)


def exportar(grupo, archivo):
    bpy.ops.object.select_all(action="DESELECT")
    for o in coleccion[grupo]:
        o.select_set(True)
    bpy.context.view_layer.objects.active = coleccion[grupo][0]
    ruta = os.path.join(UNITY, archivo + ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=ruta, use_selection=True, object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        use_mesh_modifiers=True, mesh_smooth_type="FACE", bake_anim=False)
    caras = sum(len(o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data.polygons) for o in coleccion[grupo])
    print(f"[vehiculos] {archivo}: {len(coleccion[grupo])} piezas, {caras} caras -> {ruta}")


if __name__ == "__main__":
    limpiar()
    furgoneta()
    carretilla()
    exportar("Furgoneta", "Furgoneta")
    exportar("Carretilla", "Carretilla")
    # en el .blend, la carretilla al lado para verlas juntas
    for o in coleccion["Carretilla"]:
        o.location.x += 3.0
    os.makedirs(os.path.join(ARTE, "Escenario"), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ARTE, "Escenario", "vehiculos.blend"))
