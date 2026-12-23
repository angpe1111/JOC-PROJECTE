"""Objetos de los power-ups del juego (ver Scripts/Juego/PowerUps.cs).

Cada uno mide unos 0,5 m y tiene el origen en el centro; -Y de Blender es la cara buena. Los materiales Power_* se
colorean en Scripts/Nucleo/Paleta.cs (ColoresProps).
Uso: blender --background --python powerups.py [-- vista_previa.png]
Guarda Arte/Escenario/powerups.blend y exporta Resources/ModelosEscenario/Power_*.fbx
"""
import math, os, sys
import bpy, bmesh
from mathutils import Vector

AQUI = os.path.dirname(os.path.abspath(__file__))
SALIDA = os.path.normpath(os.path.join(AQUI, "..", "..", "TallerInformatico", "Assets", "_Juego", "Resources", "ModelosEscenario"))
C = {
    "oro": (1.0, 0.70, 0.12), "oro2": (0.80, 0.48, 0.05), "rojo": (0.88, 0.06, 0.05), "metal": (0.75, 0.77, 0.80),
    "negro": (0.06, 0.07, 0.09), "gris": (0.30, 0.32, 0.36), "blanco": (0.96, 0.97, 1.0), "azul": (0.12, 0.30, 0.85),
    "pantalla": (0.05, 0.38, 0.95), "placa": (0.06, 0.42, 0.22), "rayo": (1.0, 0.82, 0.10), "naranja": (1.0, 0.45, 0.10),
}
partes = []


def mat(n):
    m = bpy.data.materials.get("Power_" + n)
    if not m:
        m = bpy.data.materials.new("Power_" + n); m.diffuse_color = (*C[n], 1); m.use_nodes = True
        b = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*C[n], 1); b.inputs["Roughness"].default_value = 0.4
    return m


def pon(o, m, suave=False, bisel=0.0):
    o.data.materials.clear(); o.data.materials.append(mat(m))
    if hasattr(o.data, "polygons"):
        for p in o.data.polygons: p.use_smooth = suave
    if bisel:
        b = o.modifiers.new("b", "BEVEL"); b.width = bisel; b.segments = 3; b.limit_method = "ANGLE"
    partes.append(o); return o


def malla(verts, caras, m, suave=False, bisel=0.0):
    me = bpy.data.meshes.new("m"); me.from_pydata(verts, [], caras); me.update()
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("m", me); bpy.context.collection.objects.link(o)
    return pon(o, m, suave, bisel)


def caja(p, t, m, bisel=0.008):
    bpy.ops.mesh.primitive_cube_add(size=1, location=p); o = bpy.context.active_object; o.scale = t
    bpy.ops.object.transform_apply(location=False, rotation=False)
    return pon(o, m, False, bisel)


def silueta(pts, y0, y1, m, bisel=0.006):
    """Figura plana (x, z) con grosor."""
    q = len(pts)
    vs = [(x, y0, z) for x, z in pts] + [(x, y1, z) for x, z in pts]
    return malla(vs, [tuple(range(q)), tuple(range(q, 2 * q))] + [(i, (i + 1) % q, q + (i + 1) % q, q + i) for i in range(q)], m, False, bisel)


def disco(perfil, m, n=40):
    """Perfil (radio, y) girado alrededor del eje Y."""
    q = len(perfil)
    vs = [(r * math.cos(2 * math.pi * k / n), y, r * math.sin(2 * math.pi * k / n)) for k in range(n) for r, y in perfil]
    fs = [(k * q + i, ((k + 1) % n) * q + i, ((k + 1) % n) * q + i + 1, k * q + i + 1) for k in range(n) for i in range(q - 1)]
    fs += [tuple(k * q for k in range(n)), tuple(k * q + q - 1 for k in range(n))]
    return malla(vs, fs, m, True)


def arco(r, g, a0, a1, y, m, n=28, q=8):
    vs, fs = [], []
    for i in range(n + 1):
        a = a0 + (a1 - a0) * i / n
        for k in range(q):
            b = 2 * math.pi * k / q; d = r + g * math.cos(b)
            vs.append((d * math.cos(a), y + g * math.sin(b), d * math.sin(a)))
    for i in range(n):
        for k in range(q): fs.append((i * q + k, i * q + (k + 1) % q, (i + 1) * q + (k + 1) % q, (i + 1) * q + k))
    fs += [tuple(range(q)), tuple(n * q + k for k in range(q))]
    return malla(vs, fs, m, True)


def texto(s, tam, x, y, z, m, detras=False, giro=0.0, grosor=.012):
    bpy.ops.object.text_add(location=(x, y, z), rotation=(math.pi / 2, giro, math.pi if detras else 0))
    o = bpy.context.active_object; o.data.body = s; o.data.size = tam; o.data.align_x = "CENTER"; o.data.align_y = "CENTER"
    o.data.extrude = grosor; o.data.offset = tam * .02; o.data.resolution_u = 3
    return pon(o, m)


def moneda():
    disco([(.215, .035), (.25, .03), (.262, .015), (.262, -.015), (.25, -.03), (.215, -.035), (.208, -.018), (.001, -.018)], "oro")
    disco([(.001, .018), (.208, .018), (.215, .035)], "oro")
    for d in (False, True):
        s = 1 if d else -1
        texto("x2", .25, 0, s * .024, 0, "oro2", d)
        for i in range(12):   # pistas de circuito que salen hacia el canto
            a = math.pi / 6 * i + .26
            p = caja((.183 * math.cos(a), s * .019, .183 * math.sin(a)), (.034, .012, .010), "oro2", 0); p.rotation_euler = (0, -a, 0)


def admin():
    caja((0, 0, -.075), (.24, .095, .33), "rojo", .03)
    caja((0, 0, .115), (.20, .08, .06), "negro", .01)
    caja((0, 0, .195), (.165, .06, .13), "metal", .006)
    for x in (-.04, .04): caja((x, 0, .215), (.034, .064, .034), "negro", 0)
    caja((0, 0, -.225), (.10, .115, .02), "negro", .005)
    for d in (False, True):
        s = 1 if d else -1
        caja((0, s * .046, -.06), (.19, .012, .16), "blanco", .004)
        texto("root", .088, 0, s * .054, -.045, "negro", d); texto(">_", .06, 0, s * .054, -.108, "rojo", d)


def reinicio():
    caja((0, .055, 0), (.50, .09, .50), "negro", .04)
    for x in (-.2, .2):
        for z in (-.2, .2): disco([(.001, -.0), (.018, -.0), (.018, -.012), (.001, -.012)], "metal", 10).location = (x, .008, z)
    disco([(.001, .02), (.215, .02), (.215, -.012), (.195, -.03), (.001, -.03)], "metal")
    disco([(.001, 0), (.178, 0), (.178, -.055), (.165, -.085), (.12, -.106), (.06, -.116), (.001, -.118)], "rojo")
    arco(.085, .0135, math.radians(125), math.radians(415), -.114, "blanco"); caja((0, -.118, .075), (.028, .026, .105), "blanco", .006)
    texto("RESET", .085, 0, .104, 0, "blanco", True)


def copia():
    L = .235
    silueta([(-L, -L), (L, -L), (L, L - .055), (L - .055, L), (-L, L)], -.028, .028, "azul", .010)
    caja((.0, 0, .150), (.25, .068, .172), "metal", .005); caja((.055, 0, .150), (.055, .072, .115), "negro", 0)
    for s in (-1, 1):
        caja((0, s * .028, -.105), (.36, .012, .225), "blanco", .004)
        for i in range(3): caja((0, s * .035, -.085 - .045 * i), (.29, .006, .010), "gris", 0)
        caja((0, s * .035, -.022), (.36, .006, .034), "naranja", 0)


def pantallazo():
    caja((0, .012, .065), (.58, .055, .40), "negro", .018)
    caja((0, -.018, .072), (.53, .010, .335), "pantalla", .004)
    texto(":(", .19, -.155, -.028, .105, "blanco", grosor=.006)
    for i, a in enumerate((.20, .24, .15)): caja((.115 - (.24 - a) / 2, -.026, .145 - .05 * i), (a, .006, .016), "blanco", 0)
    caja((-.03, -.026, -.035), (.38, .006, .016), "blanco", 0)
    caja((0, .035, .07), (.30, .05, .22), "gris", .02)
    caja((0, .03, -.175), (.07, .035, .11), "gris", .006); caja((0, .01, -.235), (.27, .17, .024), "negro", .010)


def overclock():
    caja((0, .012, 0), (.48, .026, .48), "placa", .006)
    caja((0, -.016, 0), (.33, .042, .33), "metal", .016)
    for i in range(9):
        t = -.2 + .05 * i
        for x, z, a, b in ((t, .208, .022, .034), (t, -.208, .022, .034), (.208, t, .034, .022), (-.208, t, .034, .022)):
            if abs(t) < .19: caja((x, -.003, z), (a, .012, b), "oro", 0)
    for i in range(8):
        for j in range(8): caja((-.19 + .0543 * i, .034, -.19 + .0543 * j), (.022, .03, .022), "oro", 0)
    silueta([(.035, .135), (-.085, -.018), (-.012, -.018), (-.040, -.135), (.085, .030), (.012, .030)], -.062, -.030, "rayo", .004)


TODOS = {"Moneda": moneda, "Admin": admin, "Reinicio": reinicio, "Copia": copia, "Pantallazo": pantallazo, "Overclock": overclock}

bpy.ops.wm.read_factory_settings(use_empty=True)
for i, (nombre, f) in enumerate(TODOS.items()):
    partes.clear(); f()
    bpy.ops.object.select_all(action="DESELECT")
    for o in partes: o.select_set(True)
    bpy.context.view_layer.objects.active = partes[0]
    bpy.ops.object.convert(target="MESH"); bpy.ops.object.join()
    o = bpy.context.active_object; o.name = "Power_" + nombre
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.context.scene.cursor.location = (0, 0, 0); bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    o.rotation_euler = (0, 0, math.pi); bpy.ops.object.transform_apply()   # el exportador deja -Y en +Z de Unity: media vuelta
    print("POWER", nombre, sum(len(p.vertices) - 2 for p in o.data.polygons), "triángulos", [round(x, 2) for x in o.dimensions])
    bpy.ops.export_scene.fbx(filepath=os.path.join(SALIDA, f"Power_{nombre}.fbx"), use_selection=True, object_types={"MESH"},
                             apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True, mesh_smooth_type="FACE", bake_anim=False)
    o.rotation_euler = (0, 0, math.pi + .3); o.location = ((i % 3) * .75, 0, -(i // 3) * .75)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(AQUI, "..", "Escenario", "powerups.blend"))

if "--" in sys.argv:
    sc = bpy.context.scene
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
    cam.location = (.75, -3.4, .1); cam.rotation_euler = (math.radians(82), 0, 0); cam.data.lens = 50
    sol = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sc.collection.objects.link(sol); sol.rotation_euler = (.8, .3, .2); sol.data.energy = 3
    sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True
    next(x for x in sc.world.node_tree.nodes if x.type == "BACKGROUND").inputs[0].default_value = (.35, .38, .43, 1)
    sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = 1200, 800; sc.render.filepath = sys.argv[sys.argv.index("--") + 1]
    bpy.ops.render.render(write_still=True)
