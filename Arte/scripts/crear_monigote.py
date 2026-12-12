"""
Monigote base para "Caiguda del CPD": muñeco de gominola de una pieza (cabeza y
cuerpo juntos en forma de judía), bracitos y piernas cortos, ojos de punto y un
solo color. En Unity se cambia el color del material para cada jugador.

Usa el esqueleto Humanoid y las animaciones de crear_cartoon.py.

Uso (desde la carpeta JUEGO):
    blender --background --python Arte/scripts/crear_monigote.py

Genera en Arte/Personajes/Monigote/:
    Monigote.blend, Monigote.fbx (malla + esqueleto + 8 animaciones)
    Capturas/ (frente, 3/4, cara, fotogramas de las animaciones y los 4 colores de jugador)
"""

import importlib.util
import os

import bpy
from mathutils import Vector

# Reutiliza el generador cartoon (geometría, pesos, esqueleto, animaciones, exportación)
_ruta = os.path.join(os.path.dirname(os.path.abspath(__file__)), "crear_cartoon.py")
_spec = importlib.util.spec_from_file_location("crear_cartoon", _ruta)
cc = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(cc)

NOMBRE = "Monigote"
COLOR_BASE = "#E8E4DC"                       # neutro; cada jugador lo cambia
COLORES_JUGADORES = {"P1": "#E0463C", "P2": "#3D7BE0", "P3": "#3FB45A", "P4": "#F2C230"}

# Proporciones del monigote (más rechoncho que el personaje cartoon)
cc.CARPETA = os.path.join(os.getcwd(), "Arte", "Personajes", "Monigote")
cc.HOMBRO = Vector((0.2, 0, 0.6))
cc.CODO_X, cc.MUÑECA_X = 0.32, 0.43
cc.CADERA = Vector((0.09, 0, 0.34))
CENTRO_Z, RADIO_X, RADIO_Y, RADIO_Z = 0.66, 0.23, 0.19, 0.37   # cuerpo-judía


def pesos_cuerpo(co):
    """Una sola pieza: abajo caderas, en medio columna, arriba cabeza."""
    # Transiciones largas entre huesos: así se dobla como una gominola, sin pliegues
    return cc.tramos(co.z, [(0.34, "Hips"), (0.48, "Spine"), (0.62, "Chest"), (0.78, "Neck"), (0.95, "Head")])


def frente_en(x, z):
    """Coordenada Y de la superficie delantera del cuerpo en (x, z)."""
    k = 1 - ((z - CENTRO_Z) / RADIO_Z) ** 2 - (x / RADIO_X) ** 2
    return -RADIO_Y * max(k, 0) ** 0.5


def crear_modelo():
    cc.PIEZAS.clear()
    cuerpo_mat = cc.material("Cuerpo", COLOR_BASE, 0.45)
    ojo = cc.material("Ojos", "#15151A", 0.15)
    brillo = cc.material("Brillo", "#FFFFFF", 0.1)

    # Cuerpo-judía: más ancho abajo, un poco más estrecho arriba
    cuerpo = cc.elipsoide((0, 0, CENTRO_Z), (RADIO_X, RADIO_Y, RADIO_Z), cuerpo_mat, pesos_cuerpo, seg=32, anillos=20)
    for v in cuerpo.data.vertices:
        t = (v.co.z - CENTRO_Z) / RADIO_Z                  # -1 abajo, 1 arriba
        v.co.x *= 1.0 - 0.08 * t
        v.co.y *= 1.0 - 0.06 * t

    # Ojos de punto, con un brillo pequeño
    for s in (-1, 1):
        x, z = s * 0.065, 0.86
        y = frente_en(x, z) * (1.0 - 0.08 * (z - CENTRO_Z) / RADIO_Z)
        cc.elipsoide((x, y + 0.004, z), (0.022, 0.012, 0.032), ojo, cc.fijo("Head"), seg=14, anillos=8)
        cc.elipsoide((x - 0.007, y - 0.006, z + 0.011), (0.006, 0.004, 0.007), brillo, cc.fijo("Head"), seg=8, anillos=6)

    # Bracitos de una pieza y manos de manopla
    for s, lado in ((1, "Left"), (-1, "Right")):
        z = cc.HOMBRO.z
        cc.capsula((s * 0.17, 0, z), (s * cc.MUÑECA_X, 0, z), 0.058, cuerpo_mat, cc.pesos_brazo(lado))
        cc.elipsoide((s * (cc.MUÑECA_X + 0.04), 0, z), (0.062, 0.056, 0.058), cuerpo_mat, cc.fijo(f"{lado}Hand"), seg=16, anillos=10)

    # Piernas cortas y pies redondos
    for s, lado in ((1, "Left"), (-1, "Right")):
        x = s * cc.CADERA.x
        cc.capsula((x, 0, 0.34), (x, 0, 0.1), 0.075, cuerpo_mat, cc.pesos_pierna(lado))
        cc.elipsoide((x, -0.03, 0.05), (0.08, 0.105, 0.05), cuerpo_mat, cc.fijo(f"{lado}Foot"), seg=16, anillos=10)

    for obj, regla in cc.PIEZAS:
        cc.aplicar_pesos(obj, regla)
    bpy.ops.object.select_all(action="DESELECT")
    for obj, _ in cc.PIEZAS:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = cc.PIEZAS[0][0]
    bpy.ops.object.join()
    modelo = bpy.context.active_object
    modelo.name = NOMBRE
    return modelo, cuerpo_mat


def colores_jugadores(rig, mat):
    """Una captura por color de jugador (en el juego se cambia el color del material)."""
    escena, cam, extra = cc.preparar_render()
    salida = os.path.join(cc.CARPETA, "Capturas")
    rig.animation_data.action = bpy.data.actions["Celebrar"]
    escena.frame_set(13)
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    for jugador, color in COLORES_JUGADORES.items():
        c = (*cc.srgb(color), 1)
        bsdf.inputs["Base Color"].default_value = c
        mat.diffuse_color = c
        cc.foto(escena, cam, os.path.join(salida, f"{NOMBRE}_{jugador}.png"), (1.6, -2.6, 1.3), (0, 0, 0.62), res=(420, 520))
    c = (*cc.srgb(COLOR_BASE), 1)
    bsdf.inputs["Base Color"].default_value = c
    mat.diffuse_color = c
    rig.animation_data.action = None
    escena.frame_set(0)
    for o in extra + [cam]:
        bpy.data.objects.remove(o)


def main():
    os.makedirs(cc.CARPETA, exist_ok=True)
    cc.limpiar()
    modelo, mat = crear_modelo()
    rig = cc.crear_esqueleto(NOMBRE, modelo)
    animaciones = cc.animar(rig)
    cc.exportar(NOMBRE, rig, modelo)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(cc.CARPETA, f"{NOMBRE}.blend"))
    cc.capturas(NOMBRE, rig, animaciones)
    colores_jugadores(rig, mat)
    tris = sum(len(f.vertices) - 2 for f in modelo.data.polygons)
    print(f"[monigote] {tris} triángulos, {len(animaciones)} animaciones")


main()
