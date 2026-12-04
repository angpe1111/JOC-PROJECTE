"""Al abrir un personaje en Blender: vista con materiales, malla base oculta y encuadre de la cara.

Uso: blender Arte/Personajes/Persona_2.blend --python Arte/scripts/abrir_vista.py
"""
import bpy


def preparar():
    for o in bpy.data.objects:
        if o.type == "MESH" and o.name.endswith(".body"):
            o.hide_set(True)  # malla base de MPFB: solo estorba en la vista
    for ventana in bpy.context.window_manager.windows:
        for area in ventana.screen.areas:
            if area.type != "VIEW_3D":
                continue
            espacio = area.spaces.active
            espacio.shading.type = "MATERIAL"
            espacio.overlay.show_bones = False
            region = next(r for r in area.regions if r.type == "WINDOW")
            with bpy.context.temp_override(window=ventana, area=area, region=region):
                bpy.ops.view3d.view_axis(type="FRONT")
                bpy.ops.view3d.view_all()
    return None  # el temporizador se ejecuta una sola vez


bpy.app.timers.register(preparar, first_interval=1.0)
