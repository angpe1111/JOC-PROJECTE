"""Bailes nuevos de la ruleta: el 67 y el caballito. Para Poxe y Albert.

Se ejecuta en Blender con Poxe.blend o Albert.blend abierto:
  blender --background Arte/Personajes/Albert/Albert.blend --python Arte/scripts/bailes_nuevos.py
Reutiliza las funciones de animaciones_extra.py (y, a través de él, las del personaje),
hornea los dos clips, guarda el .blend y exporta el FBX con todas las animaciones.
"""
import bpy, math, os

AQUI = os.path.dirname(os.path.abspath(__file__)) if "__file__" in dir() else r"C:\Users\angel\JUEGO\Arte\scripts"
RAIZ = os.path.normpath(os.path.join(AQUI, "..", ".."))
codigo = open(os.path.join(AQUI, "animaciones_extra.py"), encoding="utf-8").read().rsplit('if __name__ == "__main__":', 1)[0]
__file__ = os.path.join(AQUI, "animaciones_extra.py")
exec(codigo, globals())   # apuntar, girar, mover, reset, sag, ss, manos, colet, suelo_, hornear, rig, ES_ALBERT...


def baile_67(f, N=24):
    """EL 67: manos delante con las palmas arriba, subiendo y bajando a la vez que la otra baja, como una balanza"""
    reset(); u = f / N; w = math.sin(2 * math.pi * u)
    bote = abs(math.sin(2 * math.pi * u))                       # rebote de rodillas a cada golpe
    apuntar("Spine", (0, -0.02, 1)); apuntar("Spine1", (0, 0.02, 1)); apuntar("Spine2", (0, 0.04, 1))
    girar("Spine1", (0, 0, 1), 0.10 * w)                        # el torso acompaña la mano que sube
    apuntar("Neck", (0, 0.02, 1)); apuntar("Head", (0.06 * w, 0.10 - 0.06 * bote, 1))
    for L, s in (("Left", 1), ("Right", -1)):
        h = 0.55 * w * s                                        # una sube mientras la otra baja
        apuntar(L + "UpLeg", (s * 0.15, -0.05, -1)); apuntar(L + "Leg", (s * 0.05, 0.10 + 0.25 * bote, -1)); apuntar(L + "Foot", (s * 0.25, -1, -0.42))
        apuntar(L + "Shoulder", (s, 0.02, 0.12 + 0.08 * max(0.0, h)))
        apuntar(L + "Arm", (s * 0.30, -0.30, -1 + 0.35 * max(0.0, h)))   # codo pegado al cuerpo
        apuntar(L + "ForeArm", (s * 0.12, -1, h))                         # antebrazo hacia delante, arriba o abajo
        apuntar(L + "Hand", (s * 0.15, -1, h * 0.8))
        manos(L, 0.0)
    colet(0.08 * w, 0.05 * bote)
    suelo_(0.02 * bote)


def baile_caballito(f, N=64):
    """EL CABALLITO: muñecas cruzadas delante como si llevara las riendas y pasitos saltados (dos a cada lado);
    en la segunda mitad, la mano derecha sube y da vueltas al lazo por encima de la cabeza"""
    reset(); u = f / N
    tiempo = (u * 8) % 1.0                                       # ocho pasitos por ciclo
    lado = 1 if int(u * 8) % 4 < 2 else -1                       # izquierda, izquierda, derecha, derecha
    salto = math.sin(math.pi * tiempo)
    lazo = ss(0.45, 0.55, u) * (1 - ss(0.92, 1.0, u))           # cuánto está haciendo el lazo
    apuntar("Spine", (0, 0.06, 1)); apuntar("Spine1", (0, 0.08, 1)); apuntar("Spine2", (0, 0.10, 1))   # algo echado atrás, chulo
    apuntar("Neck", (0, 0.02, 1)); apuntar("Head", (0.04 * lado, 0.08 - 0.08 * salto, 1))
    mover("Hips", (0.05 * lado * salto, 0, 0))
    for L, s in (("Left", 1), ("Right", -1)):
        arriba = (s == lado)
        th = 0.6 * salto if arriba else 0.08
        apuntar(L + "UpLeg", sag(th, s * 0.22)); apuntar(L + "Leg", sag(th - (1.1 * salto if arriba else 0.2), s * 0.06))
        apuntar(L + "Foot", (s * 0.3, -1, -0.42))
        # riendas: los dos antebrazos se cruzan delante del pecho, botando con el paso
        rienda_arm = (s * 0.35, -0.55, -0.65 + 0.12 * salto)
        rienda_fore = (-s * 0.45, -1, 0.05 + 0.10 * salto)
        apuntar(L + "Shoulder", (s, 0, 0.15))
        if s < 0 and lazo > 0:
            # el lazo: brazo arriba y la mano dando vueltas sobre la cabeza
            a = 2 * math.pi * u * 6
            arm = Vector(rienda_arm).lerp(Vector((s * 0.25, -0.05, 1)), lazo)
            fore = Vector(rienda_fore).lerp(Vector((s * 0.2 + 0.6 * math.cos(a), 0.6 * math.sin(a), 0.7)), lazo)
            apuntar(L + "Arm", tuple(arm)); apuntar(L + "ForeArm", tuple(fore)); apuntar(L + "Hand", tuple(fore))
        else:
            apuntar(L + "Arm", rienda_arm); apuntar(L + "ForeArm", rienda_fore); apuntar(L + "Hand", (-s * 0.4, -1, 0))
        manos(L, 1.0)
    colet(0.12 * lado, 0.15 * salto)
    suelo_(0.07 * salto)


from mathutils import Vector

if __name__ == "__main__":
    for vieja in ("Baile_67", "Baile_Caballito"):
        if vieja in bpy.data.actions: bpy.data.actions.remove(bpy.data.actions[vieja])
    hornear("Baile_67", baile_67, 24, 1)
    hornear("Baile_Caballito", baile_caballito, 64, 1)
    rig.animation_data.action = None
    if rig.mode != 'OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.wm.save_mainfile()
    print("ACCIONES", sorted(a.name for a in bpy.data.actions))
    nombre = "Albert" if ES_ALBERT else "Poxe"
    bpy.ops.object.select_all(action='DESELECT')
    for o in bpy.context.scene.objects:
        usa_rig = o.type == 'MESH' and (o.parent == rig or any(m.type == 'ARMATURE' and m.object == rig for m in o.modifiers))
        o.select_set(o == rig or (usa_rig and o.visible_get()))
    print("EXPORTO", [o.name for o in bpy.context.selected_objects])
    bpy.context.view_layer.objects.active = rig
    for salida in (os.path.join(RAIZ, "Arte", "Personajes", nombre, nombre + ".fbx"),
                   os.path.join(RAIZ, "TallerInformatico", "Assets", "_Juego", "Modelos", nombre, nombre + ".fbx")):
        bpy.ops.export_scene.fbx(filepath=salida, use_selection=True, object_types={'ARMATURE', 'MESH'},
            apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
            bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
            bake_anim_simplify_factor=0.0, path_mode='STRIP', embed_textures=False, mesh_smooth_type='FACE')
        print("EXPORTADO", salida)
