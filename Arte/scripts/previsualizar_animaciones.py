"""
Renderiza fotogramas clave de cada animación para revisarlas sin abrir Unity.

Uso (desde la carpeta JUEGO), después de animaciones.py:
    blender --background Arte/Personajes/Persona_2.blend --python Arte/scripts/previsualizar_animaciones.py

Guarda Arte/Personajes/Capturas/anim/<Animacion>_<fotograma>.png y un primer plano de la mano.
No guarda nada en el .blend.
"""

import os

import bpy
from mathutils import Vector

ruta_capturas = os.path.join(os.path.dirname(__file__), "capturas.py")
exec(compile(open(ruta_capturas, encoding="utf-8").read().split("# vista:")[0], "capturas.py", "exec"))

salida_anim = os.path.join(salida, "anim")
os.makedirs(salida_anim, exist_ok=True)
escena.render.resolution_x = 560
escena.render.resolution_y = 700

rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
FOTOGRAMAS = {
    "Quieto": [0, 40],
    "Sentarse": [0, 14, 30],
    "Levantarse": [14],
    "Conducir": [20, 60],
    "Lanzar": [8, 13, 20],
    "Celebrar": [8, 16],
    "RecibirGolpe": [4, 11],
    "EsquivarIzq": [10],
    "EsquivarDer": [10],
    "Morir": [4, 12, 40],
}

# Asiento a la altura de las caderas cuando está sentado (solo para la vista previa)
rig.animation_data.action = bpy.data.actions["Sentarse"]
escena.frame_set(30)
caderas = rig.matrix_world @ rig.pose.bones["mixamorig:Hips"].head
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, caderas.y + 0.05, caderas.z - 0.17))
asiento = bpy.context.active_object
asiento.name = "Asiento"
asiento.scale = (0.55, 0.6, 0.12)
mat = bpy.data.materials.new("Asiento")
mat.use_nodes = True
mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.08, 0.15, 0.4, 1)
asiento.data.materials.append(mat)


def encuadrar(pos, mira, lente):
    cam.location = pos
    cam.rotation_euler = (Vector(mira) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    cam_datos.lens = lente


for nombre_anim, fotogramas in FOTOGRAMAS.items():
    rig.animation_data.action = bpy.data.actions[nombre_anim]
    for f in fotogramas:
        escena.frame_set(f)
        encuadrar((2.4, -3.1, 1.2), (0, 0.0, 0.72), 50)
        escena.render.filepath = os.path.join(salida_anim, f"{nombre_anim}_{f:02d}.png")
        bpy.ops.render.render(write_still=True)
        print("[prev]", escena.render.filepath)

# Primer plano de la mano izquierda agarrando el volante
rig.animation_data.action = bpy.data.actions["Conducir"]
escena.frame_set(0)
mano = rig.matrix_world @ rig.pose.bones["mixamorig:LeftHand"].tail
encuadrar(mano + Vector((0.35, -0.3, 0.12)), mano, 60)
escena.render.filepath = os.path.join(salida_anim, "mano_agarre.png")
bpy.ops.render.render(write_still=True)
print("[prev]", escena.render.filepath)
