"""Procesador, disipador y tarjeta gráfica (piezas de las averías nuevas).

X = ancho, Y de Blender = fondo, Z = altura; apoyadas en el suelo. Los colores van en los materiales (el juego los respeta).
Uso: blender --background --python piezas_nuevas.py -- carpeta_salida [carpeta_vista_previa]
"""
import math, os, sys
import bpy
from mathutils import Vector

ARGS = sys.argv[sys.argv.index("--") + 1:]
SALIDA, VISTA = ARGS[0], (ARGS[1] if len(ARGS) > 1 else None)
COL = {"Pcb": (.02, .22, .11), "PcbNegra": (.03, .035, .045), "Tapa": (.72, .74, .77), "TapaBorde": (.52, .54, .58), "Oro": (.85, .6, .16), "Cobre": (.78, .36, .17),
       "Aluminio": (.66, .69, .73), "Negro": (.045, .05, .06), "Aspa": (.12, .14, .17), "Morado": (.45, .22, .85), "Cian": (.08, .62, .72), "Rejilla": (.38, .4, .44), "Blanco": (.88, .9, .92), "Chip": (.02, .02, .025)}
piezas = []


def mat(n):
    m = bpy.data.materials.get("Nueva_" + n)
    if not m:
        m = bpy.data.materials.new("Nueva_" + n); m.use_nodes = True; m.diffuse_color = (*COL[n], 1)
        b = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*COL[n], 1)
        metal = n in ("Tapa", "TapaBorde", "Oro", "Cobre", "Aluminio", "Rejilla")
        b.inputs["Metallic"].default_value = .55 if metal else 0; b.inputs["Roughness"].default_value = .35 if metal else .55
    return m


def fin(o, m, bisel, seg=2):
    o.data.materials.append(mat(m))
    if bisel:
        b = o.modifiers.new("b", "BEVEL"); b.width = bisel; b.segments = seg; b.limit_method = "ANGLE"
    piezas.append(o); return o


def caja(x, y, z, ax, ay, az, m, bisel=.003, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(x, y, z), rotation=rot); o = bpy.context.active_object
    o.scale = (ax, ay, az); bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return fin(o, m, min(bisel, ax * .4, ay * .4, az * .4))


def cil(x, y, z, r, largo, m, eje="Z", lados=20, bisel=.002):
    rot = {"X": (0, math.pi / 2, 0), "Y": (math.pi / 2, 0, 0), "Z": (0, 0, 0)}[eje]
    bpy.ops.mesh.primitive_cylinder_add(vertices=lados, radius=r, depth=largo, location=(x, y, z), rotation=rot)
    return fin(bpy.context.active_object, m, min(bisel, r * .3), 1)


def aro(x, y, z, r, tubo, m, eje="Z"):
    bpy.ops.mesh.primitive_torus_add(major_radius=r, minor_radius=tubo, major_segments=28, minor_segments=8, location=(x, y, z), rotation={"Z": (0, 0, 0), "Y": (math.pi / 2, 0, 0)}[eje])
    return fin(bpy.context.active_object, m, 0)


def aspas(c, r, eje, n=9, m="Aspa"):
    """Rodete: buje y aspas curvas con inclinación."""
    v, f = [], []
    for k in range(n):
        a0 = k * 2 * math.pi / n
        for i in range(5):
            t = i / 4; rr = r * (.26 + .7 * t); a = a0 + .55 * t; an = .30 + .08 * t
            for s in (-1, 1):
                p = (math.cos(a + s * an / 2) * rr, math.sin(a + s * an / 2) * rr, s * r * .11)
                v.append(p)
        b = k * 10
        for i in range(4): f.append((b + i * 2, b + i * 2 + 1, b + i * 2 + 3, b + i * 2 + 2))
    me = bpy.data.meshes.new("aspas"); me.from_pydata(v, [], f); o = bpy.data.objects.new("aspas", me); bpy.context.collection.objects.link(o)
    s = o.modifiers.new("s", "SOLIDIFY"); s.thickness = r * .035
    o.location = c
    if eje == "Y": o.rotation_euler = (math.pi / 2, 0, 0)
    fin(o, m, 0)
    cil(*c, r * .28, r * .34, "Negro", eje, 20, .003)


def tubo(pts, r, m):
    cu = bpy.data.curves.new("t", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = r; cu.bevel_resolution = 3; cu.resolution_u = 6
    s = cu.splines.new("BEZIER"); s.bezier_points.add(len(pts) - 1)
    for b, p in zip(s.bezier_points, pts): b.co = p; b.handle_left_type = b.handle_right_type = "AUTO"
    o = bpy.data.objects.new("t", cu); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active = o
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.ops.object.convert(target="MESH")
    return fin(bpy.context.active_object, m, 0)


def texto(t, x, y, z, tam, m, rot=(0, 0, 0)):
    cu = bpy.data.curves.new("x", "FONT"); cu.body = t; cu.size = tam; cu.align_x = cu.align_y = "CENTER"; cu.extrude = .0006; cu.resolution_u = 2
    o = bpy.data.objects.new("x", cu); bpy.context.collection.objects.link(o); o.location = (x, y, z); o.rotation_euler = rot; bpy.context.view_layer.objects.active = o
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.ops.object.convert(target="MESH")
    return fin(bpy.context.active_object, m, 0)


def procesador():
    caja(0, 0, .014, .24, .24, .012, "Pcb", .003)
    # contactos por debajo y condensadores alrededor de la tapa
    for i in range(8):
        for j in range(8):
            if 2 < i < 5 and 2 < j < 5: continue
            caja(-.091 + i * .026, -.091 + j * .026, .006, .015, .015, .006, "Oro", 0)
    caja(0, 0, .024, .186, .186, .010, "TapaBorde", .004); caja(0, 0, .035, .158, .158, .016, "Tapa", .006)
    for s in (-1, 1):
        for k in range(5): caja(s * .106, -.056 + k * .028, .0235, .010, .016, .007, "Cobre", .001); caja(-.056 + k * .028, s * .106, .0235, .016, .010, .007, "Chip", .001)
    me = bpy.data.meshes.new("tri"); me.from_pydata([(-.115, -.115, .0212), (-.09, -.115, .0212), (-.115, -.09, .0212)], [], [(0, 1, 2)])
    o = bpy.data.objects.new("tri", me); bpy.context.collection.objects.link(o); fin(o, "Oro", 0)
    texto("TALLER", 0, .022, .0435, .034, "Rejilla"); texto("i9-67K", 0, -.02, .0435, .028, "Rejilla")


def disipador():
    caja(0, 0, .016, .13, .13, .022, "Cobre", .004); caja(0, 0, .034, .15, .10, .016, "Aluminio", .004)
    for s in (-1, 1):
        for y in (-.028, .028): tubo([(s * .02, y, .03), (s * .062, y, .042), (s * .078, y, .09), (s * .078, y, .285)], .0075, "Cobre"); cil(s * .078, y, .29, .0085, .012, "Cobre")
    for i in range(17): caja(0, .012, .085 + i * .0115, .215, .10, .0032, "Aluminio", 0)
    caja(0, .012, .279, .215, .10, .006, "Negro", .002); texto("FRESQUITO", 0, .012, .2825, .026, "Blanco")
    # el ventilador, delante
    y = -.062
    for s in (-1, 1): caja(s * .101, y, .176, .014, .036, .216, "Negro", .003); caja(0, y, .176 + s * .101, .216, .036, .014, "Negro", .003)
    for sx in (-1, 1):
        for sz in (-1, 1): caja(sx * .088, y, .176 + sz * .088, .036, .034, .036, "Negro", .004, (0, math.pi / 4, 0))
    aro(0, y - .012, .176, .094, .0055, "Cian", "Y"); aspas((0, y, .176), .088, "Y")


def grafica():
    # tumbada: placa abajo, carcasa con dos ventiladores arriba y chapa a un lado
    caja(0, 0, .014, .40, .165, .008, "PcbNegra", .002)
    caja(.0, .0, .006, .39, .155, .006, "Rejilla", .003)
    caja(-.055, -.091, .014, .16, .022, .006, "PcbNegra", .001)
    for i in range(13): caja(-.127 + i * .012, -.0915, .0145, .007, .019, .0075, "Oro", 0)
    for i in range(24): caja(-.17 + i * .0148, 0, .032, .003, .145, .026, "Aluminio", 0)
    # carcasa: marco con esquinas y nervio central
    for s in (-1, 1): caja(0, s * .079, .046, .40, .014, .046, "Negro", .005); caja(s * .193, 0, .046, .014, .16, .046, "Negro", .005)
    caja(0, 0, .055, .036, .16, .030, "Negro", .005); caja(0, 0, .0715, .012, .13, .004, "Morado", .001)
    for s in (-1, 1):
        caja(s * .1, .066, .064, .19, .020, .012, "Negro", .004); caja(s * .1, -.066, .064, .19, .020, .012, "Negro", .004)
        aro(s * .102, 0, .066, .071, .005, "Morado"); aspas((s * .102, 0, .058), .066, "Z", 11)
    caja(.10, .0865, .046, .13, .003, .02, "Morado", .001); texto("RTX 6767", .10, .0885, .046, .017, "Blanco", (math.pi / 2, 0, math.pi))
    caja(.03, .087, .046, .035, .012, .022, "Chip", .002)   # el conector de corriente
    # chapa con las salidas de vídeo
    caja(-.204, 0, .044, .005, .185, .092, "Tapa", .001)
    for y in (-.055, -.012, .031): caja(-.2075, y, .032, .006, .032, .012, "Chip", .001)
    for y in (-.05, -.03, -.01, .01, .03, .05): caja(-.2068, y, .068, .004, .010, .026, "Chip", .001)


def cerrar(nombre):
    bpy.ops.object.select_all(action="DESELECT")
    for o in piezas:
        o.select_set(True); bpy.context.view_layer.objects.active = o
        for m in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=m.name)
    bpy.ops.object.join(); o = bpy.context.active_object; o.name = o.data.name = nombre; piezas.clear()
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(SALIDA, nombre + ".fbx"), use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True, mesh_smooth_type="FACE", bake_anim=False)
    print("[pieza]", nombre, len(o.data.polygons), [round(v, 3) for v in o.dimensions]); return o


bpy.ops.wm.read_factory_settings(use_empty=True); obs = []
for i, (n, f) in enumerate((("Procesador", procesador), ("Disipador", disipador), ("Grafica", grafica))):
    f(); o = cerrar(n); o.location.x = (-.36, 0, .42)[i]; obs.append(o)
if VISTA:
    sc = bpy.context.scene; w = bpy.data.worlds.new("w"); sc.world = w; w.color = (.35, .37, .4)
    for e, r in ((3.2, (.6, .3, .4)), (1.2, (1.0, -.4, -1.2))):
        l = bpy.data.objects.new("l", bpy.data.lights.new("l", "SUN")); l.data.energy = e; l.rotation_euler = r; sc.collection.objects.link(l)
    c = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(c); sc.camera = c; c.location = (.0, -1.25, 1.0); c.data.lens = 42
    c.rotation_euler = (Vector((.06, 0, .08)) - c.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.resolution_x, sc.render.resolution_y = 1100, 600; sc.view_settings.view_transform = "Standard"; sc.render.filepath = os.path.join(VISTA, "piezas.png"); bpy.ops.render.render(write_still=True)
