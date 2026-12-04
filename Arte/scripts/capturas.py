"""
Capturas con luces (EEVEE) de un personaje ya creado.

Uso (desde la carpeta JUEGO):
    blender --background Arte/Personajes/Persona_2.blend --python Arte/scripts/capturas.py

Guarda las imágenes en Arte/Personajes/Capturas/<nombre del .blend>_<vista>.png
"""

import math
import os

import bpy
from mathutils import Vector

escena = bpy.context.scene
nombre = os.path.splitext(os.path.basename(bpy.data.filepath))[0]
salida = os.path.join(os.path.dirname(bpy.data.filepath), "Capturas")
os.makedirs(salida, exist_ok=True)

# Motor: EEVEE (el nombre interno cambió entre versiones de Blender)
for motor in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
    try:
        escena.render.engine = motor
        break
    except TypeError:
        continue
escena.view_settings.view_transform = "AgX"
try:
    escena.view_settings.look = "AgX - Medium High Contrast"
except TypeError:
    pass
escena.view_settings.exposure = -0.4
escena.render.resolution_x = 1000
escena.render.resolution_y = 1250
escena.render.film_transparent = False

# Ocultar la malla base de MPFB (queda debajo del cuerpo del juego)
mallas = [o for o in bpy.data.objects if o.type == "MESH"]
for o in mallas:
    if o.name.endswith(".body"):
        o.hide_render = True
visibles = [o for o in mallas if not o.hide_render]
altura = max((o.matrix_world @ Vector(c)).z for o in visibles for c in o.bound_box)

# Fondo neutro y luces de estudio
mundo = escena.world or bpy.data.worlds.new("Mundo")
escena.world = mundo
mundo.use_nodes = True
fondo = mundo.node_tree.nodes.get("Background")
fondo.inputs["Color"].default_value = (0.55, 0.57, 0.6, 1)
fondo.inputs["Strength"].default_value = 0.35


def luz(nombre_luz, tipo, energia, pos, tam=2.0):
    datos = bpy.data.lights.new(nombre_luz, tipo)
    datos.energy = energia
    if tipo == "AREA":
        datos.size = tam
    obj = bpy.data.objects.new(nombre_luz, datos)
    escena.collection.objects.link(obj)
    obj.location = pos
    obj.rotation_euler = (Vector((0, 0, altura * 0.6)) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    return obj


luces = [
    luz("Principal", "AREA", 600, (2.0, -3.0, altura * 1.3), 2.5),
    luz("Relleno", "AREA", 200, (-2.5, -2.0, altura * 0.9), 3.0),
    luz("Contra", "AREA", 350, (0.0, 3.0, altura * 1.4), 2.0),
]

cam_datos = bpy.data.cameras.new("Captura")
cam = bpy.data.objects.new("Captura", cam_datos)
escena.collection.objects.link(cam)
escena.camera = cam

# vista: (posición de la cámara, punto al que mira, objetivo en mm)
vistas = {
    "frente": ((0, -4.2, altura * 0.55), (0, 0, altura * 0.5), 45),
    "34": ((2.5, -3.4, altura * 0.65), (0, 0, altura * 0.5), 45),
    "perfil": ((4.2, 0, altura * 0.55), (0, 0, altura * 0.5), 45),
    "espalda": ((0, 4.2, altura * 0.55), (0, 0, altura * 0.5), 45),
    "cara": ((0.25, -0.95, altura * 0.93), (0, 0, altura * 0.92), 70),
    "cara_perfil": ((0.95, -0.15, altura * 0.93), (0, 0, altura * 0.92), 70),
}
for vista, (pos, mira, lente) in vistas.items():
    cam.location = pos
    cam.rotation_euler = (Vector(mira) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    cam_datos.lens = lente
    escena.render.filepath = os.path.join(salida, f"{nombre}_{vista}.png")
    bpy.ops.render.render(write_still=True)
    print("[capturas]", escena.render.filepath)

# No se guarda nada en el .blend: las luces y la cámara solo existen en esta sesión.
