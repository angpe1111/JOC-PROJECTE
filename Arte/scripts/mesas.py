"""Mesas del taller y mostradores de piezas del juego.

Se modelan con X = ancho, Y de Blender = fondo (-Y es el lado del jugador), Z = altura; origen en el suelo, al centro.
El tablero queda a 0,90 m, que es donde el juego apoya los objetos. Los materiales Mesa_* se colorean en
Scripts/Nucleo/Paleta.cs (ColoresProps); Mesa_acento toma el color de cada mesa (ver MuebleMesa.cs).

Uso: blender --background --python mesas.py [-- carpeta_para_vista_previa]
Guarda Arte/Escenario/mesas.blend y exporta Resources/ModelosEscenario/Prop_{Mesa*,Cafetera,Impresora}.fbx y ModelosPiezas/{Bebida,Patata}.fbx.
"""
import math, os, sys
import bpy

AQUI = os.path.dirname(os.path.abspath(__file__))
SALIDA = os.path.normpath(os.path.join(AQUI, "..", "..", "TallerInformatico", "Assets", "_Juego", "Resources", "ModelosEscenario"))

COLORES = {
    "Mesa_estructura": (0.09, 0.1, 0.12), "Mesa_madera": (0.62, 0.43, 0.24), "Mesa_canto": (0.42, 0.27, 0.14),
    "Mesa_chapa": (0.3, 0.33, 0.37), "Mesa_acento": (0.1, 0.4, 0.8), "Mesa_tirador": (0.75, 0.76, 0.78),
    "Mesa_goma": (0.03, 0.03, 0.035), "Mesa_tapete": (0.07, 0.13, 0.14), "Mesa_hueco": (0.05, 0.055, 0.065),
    "Mesa_cafe": (0.12, 0.08, 0.06), "Mesa_blanco": (0.86, 0.87, 0.88), "Mesa_rojo": (0.75, 0.08, 0.07),
    "Mesa_led": (0.1, 1.0, 0.3), "Mesa_cristal": (0.2, 0.12, 0.08),
    "Lata_verde": (0.05, 0.75, 0.55), "Lata_negro": (0.03, 0.04, 0.05), "Lata_metal": (0.8, 0.82, 0.84), "Lata_rayo": (1.0, 0.85, 0.1),
    "Patata_piel": (0.66, 0.45, 0.2), "Patata_ojo": (0.36, 0.22, 0.1), "Patata_chip": (0.04, 0.05, 0.06),
    "Patata_pata": (0.85, 0.75, 0.4), "Patata_placa": (0.03, 0.35, 0.15), "Patata_led": (0.1, 1.0, 0.3),
    "Mesa_caja": (0.75, 0.3, 0.06), "Mesa_carton": (0.6, 0.42, 0.23), "Mesa_papel": (0.9, 0.9, 0.87),
}


def material(n):
    m = bpy.data.materials.get(n)
    if not m:
        m = bpy.data.materials.new(n)
        m.diffuse_color = (*COLORES[n], 1)
        m.use_nodes = True
        b = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*COLORES[n], 1)
    return m


piezas = []


def caja(x, y, z, ax, ay, az, mat, bisel=0.006, rx=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(x, y, z), rotation=(rx, 0, 0))
    o = bpy.context.active_object
    o.scale = (ax, ay, az)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    o.data.materials.append(material(mat))
    if bisel:
        b = o.modifiers.new("b", "BEVEL")
        b.width = min(bisel, ax * .45, ay * .45, az * .45)
        b.segments = 2
    piezas.append(o)
    return o


def cil(x, y, z, r, largo, mat, eje="Z", lados=16):
    rot = {"X": (0, math.pi / 2, 0), "Y": (math.pi / 2, 0, 0), "Z": (0, 0, 0)}[eje]
    bpy.ops.mesh.primitive_cylinder_add(vertices=lados, radius=r, depth=largo, location=(x, y, z), rotation=rot)
    o = bpy.context.active_object
    o.data.materials.append(material(mat))
    b = o.modifiers.new("b", "BEVEL"); b.width = min(0.004, r * .3); b.segments = 1; b.limit_method = "ANGLE"
    piezas.append(o)
    return o


def bastidor(w, d):
    """Patas de tubo con pie regulable, largueros y balda baja."""
    px, py = w / 2 - .045, d / 2 - .045
    for sx in (-1, 1):
        for sy in (-1, 1):
            caja(sx * px, sy * py, .44, .055, .055, .8, "Mesa_estructura", .012)
            cil(sx * px, sy * py, .02, .034, .04, "Mesa_goma")
        caja(sx * px, 0, .79, .04, d - .14, .06, "Mesa_estructura")
        caja(sx * px, 0, .17, .035, d - .14, .035, "Mesa_estructura")
    for sy in (-1, 1):
        caja(0, sy * py, .79, w - .14, .04, .06, "Mesa_estructura")
    caja(0, 0, .19, w - .06, d - .06, .022, "Mesa_chapa", .004)


def tablero(w, d):
    caja(0, 0, .853, w, d, .05, "Mesa_madera", .01)
    caja(0, 0, .824, w - .016, d - .016, .012, "Mesa_canto", .003)
    for sx in (-1, 1):   # cantoneras de chapa
        for sy in (-1, 1):
            caja(sx * (w / 2 - .028), sy * (d / 2 - .028), .853, .064, .064, .056, "Mesa_estructura", .012)


def cajonera(cx, w, d, z0, z1, n):
    f = -d / 2 + .075
    caja(cx, .02, (z0 + z1) / 2, w, d - .2, z1 - z0, "Mesa_chapa", .008)
    h = (z1 - z0 - .02) / n
    for i in range(n):
        z = z0 + .01 + h * (i + .5)
        caja(cx, f, z, w - .03, .03, h - .014, "Mesa_acento", .008)
        caja(cx, f - .03, z + h * .18, w * .5, .014, .018, "Mesa_tirador", .005)
        for s in (-1, 1):
            caja(cx + s * w * .22, f - .02, z + h * .18, .012, .02, .012, "Mesa_tirador", 0)
        caja(cx, f - .0165, z - h * .2, w * .3, .003, h * .22, "Mesa_papel", 0)


def caja_herramientas(x, y, z):
    caja(x, y, z + .075, .3, .17, .15, "Mesa_caja", .012)
    caja(x, y, z + .152, .31, .18, .02, "Mesa_estructura", .006)
    for s in (-1, 1):
        caja(x + s * .08, y, z + .18, .016, .02, .05, "Mesa_estructura", .004)
        caja(x + s * .09, y - .092, z + .13, .03, .01, .04, "Mesa_tirador", .003)
    caja(x, y, z + .205, .18, .024, .02, "Mesa_goma", .006)


def caja_carton(x, y, z, a, f, h):
    caja(x, y, z + h / 2, a, f, h, "Mesa_carton", .006)
    caja(x, y, z + h + .001, .045, f + .002, .003, "Mesa_papel", 0)
    caja(x + a * .22, y - f / 2 - .001, z + h * .55, a * .3, .003, h * .3, "Mesa_papel", 0)


def mesa(w, d):
    bastidor(w, d)
    tablero(w, d)
    caja(0, 0, .881, w * .86, d * .8, .008, "Mesa_tapete", .003)
    caja(0, -d * .4 + .012, .8835, w * .86, .012, .008, "Mesa_acento", 0)
    caja(0, d / 2 - .012, .905, w - .13, .018, .055, "Mesa_estructura", .005)   # tope trasero
    cw = .4
    cajonera(w / 2 - .09 - cw / 2, cw, d, .3, .76, 3)
    x = -w / 2 + .27
    caja_herramientas(x, -d * .14, .2)
    caja_carton(x - .02, d * .2, .2, .3, .22, .19)
    if w > 1.3:
        caja_carton(.08, -.02, .2, .32, .3, .26)


def mostrador(w, d):
    """Mesa de piezas: cubeta con fondo oscuro y borde del color de la pieza, y rótulo inclinado delante."""
    bastidor(w, d)
    caja(0, 0, .835, w, d, .05, "Mesa_estructura", .01)
    caja(0, .06, .866, w - .06, d - .18, .016, "Mesa_hueco", 0)
    # borde: más alto detrás, abierto por delante para coger
    caja(0, d / 2 - .02, .915, w, .04, .13, "Mesa_acento", .01)
    for s in (-1, 1):
        caja(s * (w / 2 - .02), .06, .9, .04, d - .12, .1, "Mesa_acento", .01)
    caja(0, -d / 2 + .128, .885, w - .06, .024, .05, "Mesa_acento", .008)
    # atril del rótulo
    caja(0, -d / 2 + .052, .868, w, .15, .02, "Mesa_estructura", .006, rx=math.radians(32))
    caja(0, -d / 2 + .046, .8785, w - .06, .118, .004, "Mesa_hueco", 0, rx=math.radians(32))
    # frontal con cajones de reserva, dos a dos, y cajas en la balda
    for s in (-1, 1):
        caja(s * (w / 4 - .02), .03, .67, w / 2 - .09, d - .2, .22, "Mesa_chapa", .008)
        caja(s * (w / 4 - .02), -d / 2 + .1, .67, w / 2 - .11, .03, .2, "Mesa_acento", .008)
        caja(s * (w / 4 - .02), -d / 2 + .07, .7, .16, .014, .018, "Mesa_tirador", .005)
        caja(s * (w / 4 - .02), -d / 2 + .0835, .635, .13, .003, .045, "Mesa_papel", 0)
    caja_carton(-.23, -.08, .2, .34, .4, .24)
    caja_carton(.2, -.1, .2, .36, .34, .17)
    caja_carton(.18, -.08, .373, .26, .26, .12)


def cafetera():
    """Se apoya en Z = 0 (el tablero)."""
    caja(0, .04, .03, .46, .44, .06, "Mesa_cafe", .012)
    caja(0, .16, .27, .46, .2, .44, "Mesa_cafe", .015)
    caja(0, .03, .43, .46, .42, .14, "Mesa_rojo", .02)
    caja(0, .03, .503, .4, .34, .012, "Mesa_tirador", .004)
    caja(0, -.03, .066, .36, .24, .012, "Mesa_tirador", .003)          # rejilla
    for i in range(7):
        caja(-.15 + i * .05, -.03, .073, .012, .22, .004, "Mesa_goma", 0)
    for s in (-1, 1):                                                    # dos salidas con su mango y su taza
        cil(s * .1, -.05, .345, .04, .05, "Mesa_tirador")
        cil(s * .1, -.05, .31, .014, .04, "Mesa_goma")
        cil(s * .1, -.14, .345, .014, .13, "Mesa_goma", "Y")
        cil(s * .1, -.05, .11, .036, .075, "Mesa_blanco")
        cil(s * .1, -.05, .1465, .03, .004, "Mesa_cristal")
        cil(s * .1, -.183, .45, .018, .014, "Mesa_tirador", "Y")
    caja(0, -.182, .45, .09, .008, .045, "Mesa_goma", .003)
    caja(.03, -.187, .45, .012, .004, .012, "Mesa_led", 0)
    for i in range(3):                                                   # tazas encima
        cil(-.12 + i * .12, .08, .545, .036, .07, "Mesa_blanco")


def impresora():
    caja(0, .02, .06, .62, .5, .12, "Mesa_estructura", .012)
    caja(0, -.235, .06, .5, .012, .075, "Mesa_chapa", .005)            # cajón de papel
    caja(0, -.246, .075, .16, .012, .016, "Mesa_tirador", .004)
    caja(0, .02, .22, .62, .5, .2, "Mesa_blanco", .02)
    caja(-.04, -.225, .2, .44, .02, .05, "Mesa_goma", .004)            # boca de salida
    caja(-.04, -.28, .172, .36, .16, .01, "Mesa_chapa", .003)          # bandeja
    caja(-.04, -.27, .18, .24, .15, .006, "Mesa_papel", 0)
    caja(0, .05, .342, .58, .42, .045, "Mesa_estructura", .012)        # tapa del escáner
    caja(.2, -.215, .3, .17, .05, .02, "Mesa_goma", .004, rx=math.radians(35))
    caja(.17, -.235, .306, .07, .004, .03, "Mesa_led", 0, rx=math.radians(-20))


def lata():
    cil(0, 0, .12, .062, .19, "Lata_verde", lados=28)
    cil(0, 0, .017, .054, .03, "Lata_metal", lados=28)
    cil(0, 0, .222, .054, .026, "Lata_metal", lados=28)
    cil(0, 0, .055, .0628, .03, "Lata_negro", lados=28)
    cil(0, 0, .19, .0628, .02, "Lata_negro", lados=28)
    caja(0, -.012, .237, .018, .034, .005, "Lata_metal", .002)
    for s in (-1, 1):                                                    # rayo delante y detrás
        for x, z, g in ((.008, .142, -.45), (-.008, .108, -.45)):
            o = caja(x, s * .0615, z, .02, .006, .05, "Lata_rayo", 0)
            o.rotation_euler = (0, g, 0)


def patata():
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=14, radius=1, location=(0, 0, .085))
    o = bpy.context.active_object
    for v in o.data.vertices:
        x, y, z = v.co
        b = 1 + .07 * math.sin(3.1 * x + 1.3) + .06 * math.sin(4.3 * y + 2 * z) + .04 * math.cos(5 * z + 2 * x)
        v.co = (x * .13 * b, y * .092 * b * (1 + .14 * x), z * .08 * b)
    for p in o.data.polygons:
        p.use_smooth = True
    o.data.materials.append(material("Patata_piel")); piezas.append(o)
    for x, y, z in ((-.1, -.05, .1), (-.05, -.086, .075), (.085, -.066, .07), (-.075, .06, .125), (.1, .04, .11), (.03, .09, .08)):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=5, radius=.009, location=(x, y, z))
        e = bpy.context.active_object; e.data.materials.append(material("Patata_ojo")); piezas.append(e)
    caja(0, 0, .163, .115, .095, .012, "Patata_placa", .003)              # placa con su chip
    caja(-.008, 0, .175, .062, .062, .016, "Patata_chip", .003)
    for i in range(5):
        for s in (-1, 1):
            caja(-.032 + i * .012, s * .035, .172, .005, .014, .006, "Patata_pata", 0)
    caja(.04, -.025, .173, .012, .012, .01, "Patata_led", 0)


PIEZAS = os.path.join(SALIDA, "..", "ModelosPiezas")


def exportar(nombre, f, *a, carpeta=SALIDA):
    piezas.clear()
    f(*a)
    bpy.ops.object.select_all(action="DESELECT")
    for o in piezas:
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
    bpy.ops.object.convert(target="MESH")
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = o.data.name = nombre
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    o.rotation_euler.z = math.pi   # el exportador deja -Y mirando a +Z de Unity: media vuelta para que el jugador quede en -Z
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    bpy.ops.export_scene.fbx(filepath=os.path.join(carpeta, nombre + ".fbx"), use_selection=True, object_types={"MESH"},
                             apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                             use_mesh_modifiers=True, mesh_smooth_type="FACE", bake_anim=False)
    print(f"[mesas] {nombre}: {len(o.data.polygons)} caras, {tuple(round(v, 2) for v in o.dimensions)}")
    return o


bpy.ops.wm.read_factory_settings(use_empty=True)
hechas = [exportar("Prop_MesaTaller", mesa, 1.0, .96), exportar("Prop_MesaLarga", mesa, 1.6, .75),
          exportar("Prop_MesaPiezas", mostrador, 1.0, .98), exportar("Prop_Cafetera", cafetera), exportar("Prop_Impresora", impresora),
          exportar("Bebida", lata, carpeta=PIEZAS), exportar("Patata", patata, carpeta=PIEZAS)]
for i, o in enumerate(hechas):
    o.location.x = (-1.5, 0.2, 1.9, -1.3, -.4, .3, .8)[i]
    if i > 2:
        o.location.y = -1.6; o.scale = (1, 1, 1) if i < 5 else (2, 2, 2)
    o.rotation_euler.z = math.pi
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(AQUI, "..", "Escenario", "mesas.blend"))

if "--" in sys.argv:   # vista previa
    sc = bpy.context.scene
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
    cam.location = (.9, -5.6, 3.1); cam.data.lens = 42
    from mathutils import Vector
    cam.rotation_euler = (Vector((.2, -.4, .4)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "MATERIAL"
    sc.display.shading.show_cavity = True; sc.display.shading.show_shadows = True
    sc.render.resolution_x, sc.render.resolution_y = 1500, 700
    sc.render.filepath = os.path.join(sys.argv[sys.argv.index("--") + 1], "mesas.png")
    bpy.ops.render.render(write_still=True)
