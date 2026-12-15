"""Reparar de Raúl (Poxe): inclinado sobre el equipo que tiene delante, la mano izquierda sujeta
y la derecha gira como con un destornillador; mira lo que hace y de vez en cuando se recoloca.
Antes usaba "Saludar" para reparar.

Uso: blender --background Arte/Personajes/Poxe/Poxe.blend --python Arte/scripts/animacion_reparar_poxe.py
Guarda la Action "Reparar" en el .blend y exporta Poxe.fbx (con todas las animaciones) al Arte y a Unity.
"""
import bpy, math, os

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.dirname(os.path.dirname(AQUI))
codigo = open(os.path.join(AQUI, "animaciones_poxe.py"), encoding="utf-8").read().split('if __name__ == "__main__":')[0]
exec(codigo, globals())   # H, apuntar, girar, mover, reset, lowest, GROUND, ss, sag, curl, coleta, hornear...


def suelo_(extra=0.0):
    mover("Hips", (0, 0, GROUND - lowest() + extra))


def reparar_pose(f, N=60):
    reset(); u = f / N
    giro = math.sin(2 * math.pi * u * 4)                 # cuatro vueltas de destornillador por ciclo
    respira = math.sin(2 * math.pi * u)
    recoloca = ss(0.45, 0.55, u) - ss(0.6, 0.7, u)      # a mitad, se acerca un poco y vuelve
    # cuerpo un poco inclinado hacia el equipo, rodillas algo dobladas
    apuntar("Spine", (0, -0.12, 1)); apuntar("Spine1", (0, -0.18 - 0.04 * recoloca, 1)); apuntar("Spine2", (0, -0.22 - 0.05 * recoloca, 1))
    girar("Spine1", (0, 0, 1), 0.05 * respira)
    apuntar("Neck", (0, -0.25, 1)); apuntar("Head", (0.05 * math.sin(2 * math.pi * u * 2), -0.55, 1))   # mira las manos
    for L, s in (("Left", 1), ("Right", -1)):
        apuntar(L + "UpLeg", (s * 0.12, -0.18, -1)); apuntar(L + "Leg", (s * 0.04, 0.16, -1)); apuntar(L + "Foot", (s * 0.25, -1, -0.45))
    # izquierda: sujeta la pieza, casi quieta
    apuntar("LeftShoulder", (1, -0.15, 0.05))
    apuntar("LeftArm", (0.35, -0.8, -0.38))
    apuntar("LeftForeArm", (-0.35, -1, 0.32 + 0.02 * respira))
    apuntar("LeftHand", (-0.25, -1, -0.1))
    curl("Left", 55)
    # derecha: el destornillador, girando la muñeca y empujando un poco
    apuntar("RightShoulder", (-1, -0.2, 0.08))
    apuntar("RightArm", (-0.3, -0.85, -0.34 + 0.05 * recoloca))
    apuntar("RightForeArm", (0.25, -1, 0.26 + 0.04 * abs(giro)))
    apuntar("RightHand", (0.15, -1, -0.15))
    girar("RightHand", (0, -1, 0), 0.6 * giro)            # la vuelta de muñeca
    curl("Right", 75)
    coleta(0.06 * math.sin(2 * math.pi * u * 2), 0.1)
    suelo_()


if __name__ == "__main__":
    hornear("Reparar", reparar_pose, 60, 1)
    rig.animation_data.action = None
    if rig.mode != 'OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.wm.save_mainfile()
    print("ACCIONES", sorted(a.name for a in bpy.data.actions))
    # exportar con todas las animaciones (mismos ajustes que el resto de personajes)
    for o in bpy.context.scene.objects:
        usa_rig = o.type == 'MESH' and (o.parent == rig or any(m.type == 'ARMATURE' and m.object == rig for m in o.modifiers))
        o.select_set(o == rig or (usa_rig and o.visible_get()))
    print("EXPORTO", [o.name for o in bpy.context.selected_objects])
    bpy.context.view_layer.objects.active = rig
    for salida in (os.path.join(RAIZ, "Arte", "Personajes", "Poxe", "Poxe.fbx"),
                   os.path.join(RAIZ, "TallerInformatico", "Assets", "_Juego", "Modelos", "Poxe", "Poxe.fbx")):
        bpy.ops.export_scene.fbx(filepath=salida, use_selection=True, object_types={'ARMATURE', 'MESH'},
            apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
            bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
            bake_anim_simplify_factor=0.0, path_mode='STRIP', embed_textures=False, mesh_smooth_type='FACE')
        print("EXPORTADO", salida)
