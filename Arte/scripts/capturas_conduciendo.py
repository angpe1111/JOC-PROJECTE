"""
Vista previa del personaje sentado al volante, como irá en el kart.

Uso (desde la carpeta JUEGO):
    blender --background Arte/Personajes/Persona_2.blend --python Arte/scripts/capturas_conduciendo.py

Solo cambia la pose para las capturas: el .blend no se guarda. En el juego la pose
vendrá de una animación (por ejemplo una de conducir de Mixamo).
"""

import os

import bpy
from mathutils import Matrix, Vector

escena = bpy.context.scene
nombre = os.path.splitext(os.path.basename(bpy.data.filepath))[0]
salida = os.path.join(os.path.dirname(bpy.data.filepath), "Capturas")
os.makedirs(salida, exist_ok=True)

rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="POSE")

# Dirección a la que apunta cada hueso (espacio del esqueleto: el personaje mira a -Y, Z arriba).
# Lado izquierdo del personaje = +X.
DIRECCIONES = {
    "UpLeg": (0.08, -1.0, -0.12),     # muslos hacia delante
    "Leg": (0.0, -0.45, -1.0),        # espinillas hacia abajo, un poco adelantadas
    "Foot": (0.0, -1.0, -0.35),
    "Arm": (0.30, -0.75, -0.55),      # brazos hacia el volante
    "ForeArm": (-0.15, -1.0, 0.12),
    "Hand": (-0.1, -1.0, 0.05),
}
ORDEN = ["UpLeg", "Leg", "Foot", "Arm", "ForeArm", "Hand"]  # de padres a hijos


def apuntar(pb, direccion):
    destino = Vector(direccion).normalized()
    actual = pb.matrix.to_3x3() @ Vector((0, 1, 0))       # los huesos apuntan por su eje Y
    giro = actual.rotation_difference(destino).to_matrix().to_4x4()
    cabeza = pb.matrix.translation.copy()
    pb.matrix = Matrix.Translation(cabeza) @ giro @ Matrix.Translation(-cabeza) @ pb.matrix
    bpy.context.view_layer.update()


# Primero la columna (de ella cuelgan brazos y cabeza): espalda apenas reclinada,
# cabeza mirando al frente, como en un asiento de kart
for hueso, direccion in (("Spine", (0, 0.06, 1)), ("Spine1", (0, 0.0, 1)), ("Spine2", (0, -0.03, 1)),
                         ("Neck", (0, -0.12, 1)), ("Head", (0, -0.05, 1))):
    pb = rig.pose.bones.get(f"mixamorig:{hueso}")
    if pb:
        apuntar(pb, direccion)

for parte in ORDEN:
    for lado, signo in (("Left", 1), ("Right", -1)):
        pb = rig.pose.bones.get(f"mixamorig:{lado}{parte}")
        if pb is None:
            continue
        dx, dy, dz = DIRECCIONES[parte]
        apuntar(pb, (dx * signo, dy, dz))

bpy.ops.object.mode_set(mode="OBJECT")

# Asiento sencillo para que se entienda la pose
caderas = rig.matrix_world @ rig.pose.bones["mixamorig:Hips"].head
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, caderas.y + 0.05, caderas.z - 0.16))
asiento = bpy.context.active_object
asiento.scale = (0.55, 0.6, 0.12)
mat = bpy.data.materials.new("Asiento")
mat.use_nodes = True
mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.08, 0.15, 0.4, 1)
asiento.data.materials.append(mat)

# Reutiliza luces, fondo y motor del script de capturas
exec(compile(open(os.path.join(os.path.dirname(__file__), "capturas.py"), encoding="utf-8").read().split("# vista:")[0],
             "capturas.py", "exec"))

altura_cabeza = (rig.matrix_world @ rig.pose.bones["mixamorig:Head"].head).z
vistas = {
    "conduciendo_34": ((1.9, -2.6, altura_cabeza + 0.25), (0, -0.25, altura_cabeza - 0.45), 45),
    "conduciendo_frente": ((0, -3.0, altura_cabeza + 0.1), (0, -0.25, altura_cabeza - 0.45), 45),
}
for vista, (pos, mira, lente) in vistas.items():
    cam.location = pos
    cam.rotation_euler = (Vector(mira) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    cam_datos.lens = lente
    escena.render.filepath = os.path.join(salida, f"{nombre}_{vista}.png")
    bpy.ops.render.render(write_still=True)
    print("[capturas]", escena.render.filepath)
