"""
Animaciones del personaje: Quieto, Sentarse, Levantarse, Conducir, Lanzar,
Celebrar, RecibirGolpe, EsquivarIzq, EsquivarDer y Morir.

Uso (desde la carpeta JUEGO), después de crear el personaje con crear_humano_mpfb.py:
    blender --background Arte/Personajes/Persona_2.blend --python Arte/scripts/animaciones.py

Añade las animaciones al .blend y vuelve a exportar <Nombre>.fbx con ellas dentro.
En Unity: el FBX con Rig = Humanoid; cada animación aparece como un clip.

Cada pose se describe con la dirección a la que apunta cada hueso (espacio del
esqueleto: el personaje mira a -Y, Z hacia arriba, su izquierda es +X). Así no hay
que adivinar ángulos de cada hueso. Los pies se apoyan solos en el suelo.
"""

import math
import os

import bpy
from mathutils import Matrix, Quaternion, Vector

PREFIJO = "mixamorig:"
nombre = os.path.splitext(os.path.basename(bpy.data.filepath))[0]
carpeta = os.path.dirname(bpy.data.filepath)

rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
basemesh = next((o for o in bpy.data.objects if o.type == "MESH" and o.name.endswith(".body")), None)
for pb in rig.pose.bones:
    pb.rotation_mode = "QUATERNION"


# ---------------------------------------------------------------------------
# Herramientas de pose
# ---------------------------------------------------------------------------
def hueso(n):
    return rig.pose.bones.get(PREFIJO + n)


def reiniciar():
    for pb in rig.pose.bones:
        pb.location = (0, 0, 0)
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()


def apuntar(pb, direccion):
    destino = Vector(direccion).normalized()
    actual = pb.matrix.to_3x3() @ Vector((0, 1, 0))       # los huesos apuntan por su eje Y
    giro = actual.rotation_difference(destino).to_matrix().to_4x4()
    cabeza = pb.matrix.translation.copy()
    pb.matrix = Matrix.Translation(cabeza) @ giro @ Matrix.Translation(-cabeza) @ pb.matrix
    bpy.context.view_layer.update()


def mover_caderas(desplazamiento):
    pb = hueso("Hips")
    m = pb.matrix.copy()
    m.translation += Vector(desplazamiento)
    pb.matrix = m
    bpy.context.view_layer.update()


def curvar_dedos(lado, angulo, pulgar=None):
    """Cierra los dedos girando cada falange sobre su eje X local."""
    a = math.radians(angulo)
    for dedo in ("Index", "Middle", "Ring", "Pinky"):
        for i in (1, 2, 3):
            pb = hueso(f"{lado}Hand{dedo}{i}")
            if pb:
                pb.rotation_quaternion = pb.rotation_quaternion @ Quaternion((1, 0, 0), a)
    for i in (2, 3):
        pb = hueso(f"{lado}HandThumb{i}")
        if pb:
            pb.rotation_quaternion = pb.rotation_quaternion @ Quaternion((1, 0, 0), math.radians(pulgar if pulgar is not None else angulo * 0.5))
    bpy.context.view_layer.update()


def punto_mas_bajo_pies():
    zs = []
    for lado in ("Left", "Right"):
        for n in ("Foot", "ToeBase"):
            pb = hueso(lado + n)
            if pb:
                zs.append((rig.matrix_world @ pb.tail).z)
                zs.append((rig.matrix_world @ pb.head).z)
    return min(zs)


reiniciar()
SUELO_REPOSO = punto_mas_bajo_pies()


def simetrico(parte, d):
    """Misma dirección para los dos lados, reflejada en X."""
    return {"Left" + parte: d, "Right" + parte: (-d[0], d[1], d[2])}


def aplicar(pose):
    """pose = {"columna": {...}, "huesos": {...}, "dedos": {"Left": ang, "Right": ang},
               "caderas_y": desplazamiento hacia atrás}"""
    reiniciar()
    if pose.get("caderas_y"):
        mover_caderas((0, pose["caderas_y"], 0))
    for n, d in pose.get("columna", {}).items():     # primero la columna: de ella cuelga el resto
        if hueso(n):
            apuntar(hueso(n), d)
    orden = ("UpLeg", "Leg", "Foot", "Shoulder", "Arm", "ForeArm", "Hand")
    for parte in orden:
        for lado in ("Left", "Right"):
            d = pose.get("huesos", {}).get(lado + parte)
            if d and hueso(lado + parte):
                apuntar(hueso(lado + parte), d)
    for lado, ang in pose.get("dedos", {}).items():
        curvar_dedos(lado, ang)
    # Pies al suelo: baja (o sube) las caderas lo que haga falta
    mover_caderas((0, 0, SUELO_REPOSO - punto_mas_bajo_pies()))


def mezclar(base, **cambios):
    """Copia de una pose cambiando algunos huesos."""
    nueva = {k: (dict(v) if isinstance(v, dict) else v) for k, v in base.items()}
    for clave, valor in cambios.items():
        if isinstance(valor, dict):
            nueva.setdefault(clave, {}).update(valor)
        else:
            nueva[clave] = valor
    return nueva


# ---------------------------------------------------------------------------
# Poses
# ---------------------------------------------------------------------------
COLUMNA_RECTA = {"Spine": (0, 0, 1), "Spine1": (0, 0, 1), "Spine2": (0, 0, 1),
                 "Neck": (0, -0.06, 1), "Head": (0, -0.03, 1)}

DE_PIE = {
    "columna": COLUMNA_RECTA,
    "huesos": {**simetrico("Arm", (0.17, 0.02, -1)), **simetrico("ForeArm", (0.1, -0.15, -1)),
               **simetrico("Hand", (0.05, -0.1, -1)),
               **simetrico("UpLeg", (0.06, 0, -1)), **simetrico("Leg", (0, 0.03, -1)),
               **simetrico("Foot", (0, -1, -0.55))},
    "dedos": {"Left": 15, "Right": 15},
}

DE_PIE_RESPIRA = mezclar(DE_PIE, columna={"Spine2": (0, 0.03, 1), "Head": (0, -0.05, 1)},
                         huesos={**simetrico("Arm", (0.19, 0.03, -1))})

AGACHADO = {   # a medio sentarse: inclinado hacia delante, rodillas dobladas
    "columna": {"Spine": (0, -0.5, 1), "Spine1": (0, -0.3, 1), "Spine2": (0, -0.15, 1),
                "Neck": (0, 0.05, 1), "Head": (0, -0.1, 1)},
    "huesos": {**simetrico("Arm", (0.25, -0.75, -0.6)), **simetrico("ForeArm", (0.1, -1, -0.35)),
               **simetrico("Hand", (0.05, -1, -0.3)),
               **simetrico("UpLeg", (0.08, -0.75, -0.65)), **simetrico("Leg", (0, 0.25, -1)),
               **simetrico("Foot", (0, -1, -0.45))},
    "dedos": {"Left": 20, "Right": 20},
    "caderas_y": 0.2,          # al sentarse las caderas van hacia atrás, hacia el asiento
}

SENTADO = {    # al volante del kart
    "columna": {"Spine": (0, 0.06, 1), "Spine1": (0, 0, 1), "Spine2": (0, -0.03, 1),
                "Neck": (0, -0.12, 1), "Head": (0, -0.05, 1)},
    "huesos": {**simetrico("Arm", (0.30, -0.75, -0.55)), **simetrico("ForeArm", (-0.15, -1, 0.12)),
               **simetrico("Hand", (-0.1, -1, 0.05)),
               **simetrico("UpLeg", (0.08, -1, -0.12)), **simetrico("Leg", (0, -0.45, -1)),
               **simetrico("Foot", (0, -1, -0.35))},
    "dedos": {"Left": 60, "Right": 60},       # agarrando el volante
    "caderas_y": 0.32,                         # sentado detrás de donde estaba de pie
}

# Girar el volante: un brazo sube y el otro baja
GIRO_IZQ = mezclar(SENTADO, huesos={"LeftArm": (0.32, -0.7, -0.4), "LeftForeArm": (-0.25, -1, 0.3),
                                    "RightArm": (-0.28, -0.8, -0.68), "RightForeArm": (0.1, -1, -0.05)},
                   columna={"Head": (0.06, -0.05, 1)})
GIRO_DER = mezclar(SENTADO, huesos={"RightArm": (-0.32, -0.7, -0.4), "RightForeArm": (0.25, -1, 0.3),
                                    "LeftArm": (0.28, -0.8, -0.68), "LeftForeArm": (-0.1, -1, -0.05)},
                   columna={"Head": (-0.06, -0.05, 1)})

# Lanzar con la derecha (su derecha es -X) sin soltar el volante con la izquierda
PREPARAR = mezclar(SENTADO, huesos={"RightArm": (-0.35, 0.35, 0.85), "RightForeArm": (-0.05, 0.75, 0.6),
                                    "RightHand": (0, 0.8, 0.5)},
                   columna={"Spine2": (0, 0.12, 1)}, dedos={"Right": 70})
SOLTAR = mezclar(SENTADO, huesos={"RightArm": (-0.15, -0.85, 0.5), "RightForeArm": (-0.05, -1, 0.3),
                                  "RightHand": (0, -1, 0.2)},
                 columna={"Spine2": (0, -0.15, 1)}, dedos={"Right": 5})
SEGUIR = mezclar(SENTADO, huesos={"RightArm": (-0.05, -0.75, -0.65), "RightForeArm": (0.25, -0.8, -0.5),
                                  "RightHand": (0.3, -0.8, -0.5)},
                 columna={"Spine2": (0, -0.1, 1)}, dedos={"Right": 15})

# Celebrar: brazos arriba con los puños cerrados y "puño al aire" dos veces
BRAZOS_ARRIBA = mezclar(SENTADO, huesos={**simetrico("Arm", (0.45, -0.15, 0.9)), **simetrico("ForeArm", (0.2, -0.1, 1)),
                                         **simetrico("Hand", (0.1, 0, 1))},
                        columna={"Spine2": (0, 0.1, 1), "Neck": (0, 0.05, 1), "Head": (0, 0.12, 1)},
                        dedos={"Left": 85, "Right": 85})
PUÑOS_ABAJO = mezclar(SENTADO, huesos={**simetrico("Arm", (0.5, -0.3, 0.3)), **simetrico("ForeArm", (-0.2, -0.3, 1)),
                                       **simetrico("Hand", (-0.1, -0.2, 1))},
                      columna={"Spine2": (0, -0.06, 1), "Head": (0, -0.12, 1)},
                      dedos={"Left": 85, "Right": 85})

# Recibir un golpe (desde su derecha): latigazo hacia atrás y a un lado, rebote y recuperación
GOLPE = mezclar(SENTADO, columna={"Spine": (0.15, 0.3, 1), "Spine1": (0.1, 0.2, 1), "Spine2": (0.08, 0.25, 1),
                                  "Neck": (0.1, 0.3, 1), "Head": (0.15, 0.35, 1)},
                huesos={**simetrico("Arm", (0.75, -0.2, -0.2)), **simetrico("ForeArm", (0.6, -0.5, 0.4)),
                        **simetrico("Hand", (0.5, -0.5, 0.5))},
                dedos={"Left": 10, "Right": 10})
REBOTE = mezclar(SENTADO, columna={"Spine": (0, -0.25, 1), "Spine1": (0, -0.2, 1), "Spine2": (0, -0.15, 1),
                                   "Neck": (0, -0.3, 1), "Head": (-0.05, -0.35, 1)},
                 huesos={**simetrico("Arm", (0.3, -0.7, -0.65)), **simetrico("ForeArm", (-0.1, -1, -0.1))},
                 dedos={"Left": 40, "Right": 40})
AGITADO = mezclar(SENTADO, columna={"Head": (0.08, -0.08, 1)})

def espejo(pose):
    """La misma pose reflejada: lo que hacía hacia la izquierda lo hace hacia la derecha."""
    def cambiar_lado(n):
        return "Right" + n[4:] if n.startswith("Left") else "Left" + n[5:] if n.startswith("Right") else n
    nueva = dict(pose)
    nueva["columna"] = {n: (-d[0], d[1], d[2]) for n, d in pose.get("columna", {}).items()}
    nueva["huesos"] = {cambiar_lado(n): (-d[0], d[1], d[2]) for n, d in pose.get("huesos", {}).items()}
    nueva["dedos"] = {cambiar_lado(l): a for l, a in pose.get("dedos", {}).items()}
    return nueva


# Esquivar: se agacha hacia un lado (su izquierda, +X) sin soltar el volante
ESQUIVA_IZQ = mezclar(SENTADO, columna={"Spine": (0.7, -0.35, 1), "Spine1": (0.65, -0.4, 1), "Spine2": (0.55, -0.45, 1),
                                        "Neck": (0.45, -0.6, 1), "Head": (0.35, -0.7, 1)},
                      huesos={"LeftArm": (0.45, -0.6, -0.7), "RightArm": (-0.1, -0.85, -0.45)})
ESQUIVA_DER = espejo(ESQUIVA_IZQ)

# Morir: golpe muy fuerte hacia atrás, se desploma hacia delante y queda inerte
GOLPE_FUERTE = mezclar(SENTADO, columna={"Spine": (0, 0.45, 1), "Spine1": (0, 0.35, 1), "Spine2": (0, 0.3, 1),
                                         "Neck": (0, 0.45, 1), "Head": (0, 0.5, 1)},
                       huesos={**simetrico("Arm", (0.6, 0.1, 0.5)), **simetrico("ForeArm", (0.5, 0.2, 0.7)),
                               **simetrico("Hand", (0.4, 0.2, 0.8))},
                       dedos={"Left": 5, "Right": 5})
DESPLOMADO = mezclar(SENTADO, columna={"Spine": (0.2, -0.35, 1), "Spine1": (0.2, -0.4, 1), "Spine2": (0.15, -0.45, 1),
                                       "Neck": (0.1, -0.9, 1), "Head": (0.25, -1, 0.6)},
                     huesos={**simetrico("Arm", (0.25, -0.05, -1)), **simetrico("ForeArm", (0.15, -0.2, -1)),
                             **simetrico("Hand", (0.1, -0.2, -1)), **simetrico("UpLeg", (0.25, -1, -0.12))},
                     dedos={"Left": 25, "Right": 25})
DESPLOMADO_REBOTE = mezclar(DESPLOMADO, columna={"Neck": (0.1, -0.75, 1), "Head": (0.2, -0.85, 0.7)})

ANIMACIONES = {
    # nombre: [(fotograma, pose), ...]   (30 fotogramas = 1 segundo)
    "Quieto": [(0, DE_PIE), (40, DE_PIE_RESPIRA), (80, DE_PIE)],
    "Sentarse": [(0, DE_PIE), (14, AGACHADO), (30, SENTADO)],
    "Levantarse": [(0, SENTADO), (14, AGACHADO), (30, DE_PIE)],
    "Conducir": [(0, SENTADO), (20, GIRO_IZQ), (40, SENTADO), (60, GIRO_DER), (80, SENTADO)],
    "Lanzar": [(0, SENTADO), (8, PREPARAR), (13, SOLTAR), (20, SEGUIR), (32, SENTADO)],
    "Celebrar": [(0, SENTADO), (8, BRAZOS_ARRIBA), (16, PUÑOS_ABAJO), (24, BRAZOS_ARRIBA),
                 (32, PUÑOS_ABAJO), (40, BRAZOS_ARRIBA), (54, SENTADO)],
    "RecibirGolpe": [(0, SENTADO), (4, GOLPE), (11, REBOTE), (18, AGITADO), (30, SENTADO)],
    "EsquivarIzq": [(0, SENTADO), (6, ESQUIVA_IZQ), (14, ESQUIVA_IZQ), (24, SENTADO)],
    "EsquivarDer": [(0, SENTADO), (6, ESQUIVA_DER), (14, ESQUIVA_DER), (24, SENTADO)],
    # Morir no vuelve a la pose inicial: termina desplomado (no es un bucle)
    "Morir": [(0, SENTADO), (4, GOLPE_FUERTE), (20, DESPLOMADO), (26, DESPLOMADO_REBOTE), (32, DESPLOMADO),
              (45, DESPLOMADO)],
}


# ---------------------------------------------------------------------------
# Crear las acciones
# ---------------------------------------------------------------------------
def crear_acciones():
    escena = bpy.context.scene
    escena.render.fps = 30
    rig.animation_data_create()
    for nombre_anim, claves in ANIMACIONES.items():
        vieja = bpy.data.actions.get(nombre_anim)
        if vieja:
            bpy.data.actions.remove(vieja)
        accion = bpy.data.actions.new(nombre_anim)
        accion.use_fake_user = True
        rig.animation_data.action = accion
        for fotograma, pose in claves:
            aplicar(pose)
            for pb in rig.pose.bones:
                pb.keyframe_insert("rotation_quaternion", frame=fotograma)
                pb.keyframe_insert("location", frame=fotograma)
        print(f"[anim] {nombre_anim}: {claves[-1][0]} fotogramas")
    rig.animation_data.action = None
    reiniciar()


def exportar():
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    for obj in bpy.data.objects:
        if obj.type == "MESH" and obj is not basemesh and obj.name != "Asiento":
            obj.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(carpeta, f"{nombre}.fbx"),
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        use_armature_deform_only=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        path_mode="COPY",
        embed_textures=True,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True,
    )


bpy.ops.object.mode_set(mode="OBJECT") if bpy.context.object and bpy.context.object.mode != "OBJECT" else None
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="POSE")
crear_acciones()
bpy.ops.object.mode_set(mode="OBJECT")
exportar()
bpy.ops.wm.save_mainfile()
print(f"[anim] Exportado {nombre}.fbx con {len(ANIMACIONES)} animaciones")
