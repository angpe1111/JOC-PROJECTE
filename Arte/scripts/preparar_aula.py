"""Prepara el aula (Arte/Escenario/aulaversion1.blend) como mapa del juego con vista desde arriba.

- Quita el techo, las luces de techo y los conductos (taparían la cámara).
- Quita los muebles que el juego pone con su propia lógica (racks, estanterías, mesas de trabajo, SAI...).
- Separa las paredes (a su altura real) del suelo; el juego las recorta donde tapan al jugador.
- Abre pasos anchos entre el pasillo central y las cuatro salas, y puertas al lavabo.
- Exporta a TallerInformatico/Assets/_Juego/Escenario/Aula.fbx (o a la ruta que se pase tras "--").

Uso:  blender --background aulaversion1.blend --python preparar_aula.py [-- salida.fbx]
No guarda el .blend: el original queda igual.
"""
import sys, os, bpy, bmesh
from mathutils import Vector

ALTO_PARED = None   # None = paredes a su altura real (el juego las recorta donde tapan al jugador)

# lo que pone el juego (o estorba desde arriba)
QUITAR = (
    'roof', 'Techo', 'Panel_Luz', 'Fluorescente', 'Conducto', 'Bandeja_Cables',
    'Rack_Servidores', 'Mesa_Trabajo', 'Estanteria_Almacen', 'Caja_Carton', 'Caja_Archivo', 'Pale',
    'Climatizacion_CRAC', 'SAI', 'Caja_Servidor_Nuevo', 'Carrito_Piezas', 'Switch_Red', 'Bobina_Cable',
    'Extintor.002', 'Extintor.003', 'Extintor_Nube', 'Escalera_Tijera', 'Contenedor_Reciclaje', 'RAM', 'Portatil_Diagnostico',
    'Mostrador_Soporte', 'Mesa_Telefono', 'Telefono', 'Cuadro_Electrico', 'Fregona', 'Television_CRT.002',
    'Mesa_Puesto_Control.001', 'Monitor.001', 'Monitor.002', 'Fuente_Alimentacion', 'Destornillador_Electrico',
    'SSD', 'Ventilador',
    'Mesa_Aula.021', 'Mesa_Aula.022', 'Monitor_Lenovo.001', 'Monitor_Lenovo.002', 'Torre_PC.001', 'Torre_PC.002',
    'Teclado', 'Raton',   # mesa del profe: la pone el juego (se cuelga en plena clase)
    'Mesa_Aula', 'Silla_Aula', 'Monitor_Lenovo', 'Torre_PC', 'Placa_ESP32',   # sala de abajo a la derecha: ahí van racks
    'Cartel_Salida.001', 'Canaleta_Enchufes.001', 'Canaleta_Enchufes.002',   # colgaban de paredes que ya no están
) + tuple(f'Monitor.{i:03d}' for i in range(3, 11))

# pasos que se abren (x0, x1, y0, y1) en coordenadas de Blender
PASOS = [
    (-4.4, -3.2, -2.2, 2.2),    # pasillo central <-> ala oeste
    (3.2, 4.4, -2.2, 2.2),      # pasillo central <-> ala este
    (-7.5, -3.2, -0.6, 0.2),    # sala noroeste <-> sala suroeste
    (3.2, 7.5, -0.3, 0.5),      # sala noreste <-> sala sureste
    (-2.8, -1.8, -2.8, -2.0),   # puerta del lavabo (váter)
    (1.6, 2.6, -2.8, -2.0),     # puerta del lavabo (lavamanos)
    # mapa nuevo (como la imagen de referencia):
    (-1.95, 3.05, 3.0, 9.85),   # cubículos de arriba en el centro -> laboratorio abierto
    (-4.35, 3.3, -9.85, -2.0),  # aseos -> muelle de carga abierto
    (7.3, 8.3, -6.4, -5.8),     # puerta del aseo nuevo (cuartito de la esquina sureste)
    (14.6, 15.4, -3.4, -1.8),   # entrada de clientes (pared este)
    (-3.7, -1.1, -10.6, -9.4),  # persiana del muelle: por aquí entra la furgoneta
]

sc = bpy.context.scene

def quitar(o):
    for h in list(o.children):
        quitar(h)
    bpy.data.objects.remove(o, do_unlink=True)

for nombre in [o.name for o in sc.objects]:
    o = bpy.data.objects.get(nombre)
    if o and nombre.startswith(QUITAR):
        quitar(o)

# ---- solo arquitectura: fuera todos los muebles y objetos menos el extintor junto a los servidores ----
SOLO_EXTINTOR = False   # True = solo arquitectura y el extintor de los servidores
if SOLO_EXTINTOR:
    conservar = set()
    def con_hijos(o):
        conservar.add(o.name)
        for h in o.children:
            if not h.name.startswith('Extintor_Nube'):   # la nube del disparo no se ve en reposo
                con_hijos(h)
    for n in ('planta_quarta', 'Extintor.001', 'Cartel_Extintor.001'):
        o = bpy.data.objects.get(n)
        if o:
            con_hijos(o)
            while o.parent:   # sus padres también (si no, se moverían)
                o = o.parent
                conservar.add(o.name)
    for nombre in [o.name for o in sc.objects]:
        o = bpy.data.objects.get(nombre)
        if o and nombre not in conservar:
            bpy.data.objects.remove(o, do_unlink=True)
    print(f"[aula] objetos que quedan: {sorted(conservar)}")

# ---- paredes: abrir pasos y bajarlas ----
suelo = bpy.data.objects['planta_quarta']
bm = bmesh.new()
bm.from_mesh(suelo.data)
mw = suelo.matrix_world
assert (mw.to_translation().length < 1e-4), "planta_quarta tiene que estar en el origen"

cortes = set()
for x0, x1, y0, y1 in PASOS:
    cortes |= {('x', x0), ('x', x1), ('y', y0), ('y', y1)}
for eje, v in sorted(cortes):
    geo = bm.verts[:] + bm.edges[:] + bm.faces[:]
    n = Vector((1, 0, 0)) if eje == 'x' else Vector((0, 1, 0))
    bmesh.ops.bisect_plane(bm, geom=geo, plane_co=n * v, plane_no=n)

borrar = []
for f in bm.faces:
    c = f.calc_center_median()
    if max(v.co.z for v in f.verts) < 0.15:
        continue   # suelo
    for x0, x1, y0, y1 in PASOS:
        if x0 < c.x < x1 and y0 < c.y < y1:
            borrar.append(f)
            break
bmesh.ops.delete(bm, geom=borrar, context='FACES')
# copia para las colisiones: paredes a altura completa y sin suelo (no se puede saltar por encima)
bmc = bm.copy()
bmesh.ops.delete(bmc, geom=[f for f in bmc.faces if max(v.co.z for v in f.verts) < 0.15], context='FACES')
mc = bpy.data.meshes.new('colision_paredes')
bmc.to_mesh(mc); bmc.free()
oc = bpy.data.objects.new('colision_paredes', mc)
sc.collection.objects.link(oc)

if ALTO_PARED:
    for v in bm.verts:
        if v.co.z > ALTO_PARED:
            v.co.z = ALTO_PARED
# paredes en su propio objeto ("paredes"): el juego les pone un material que se recorta junto al jugador
bmp = bm.copy()
bmesh.ops.delete(bmp, geom=[f for f in bmp.faces if max(v.co.z for v in f.verts) < 0.15], context='FACES')
mp = bpy.data.meshes.new('paredes')
bmp.to_mesh(mp); bmp.free()
for m in suelo.data.materials:
    mp.materials.append(m)
op = bpy.data.objects.new('paredes', mp)
sc.collection.objects.link(op)
bmesh.ops.delete(bm, geom=[f for f in bm.faces if max(v.co.z for v in f.verts) >= 0.15], context='FACES')
bm.to_mesh(suelo.data)
bm.free()
print(f"[aula] pasos abiertos: {len(borrar)} caras de pared quitadas")

# ---- texturas a 1024 como mucho (el FBX las lleva dentro) ----
for im in bpy.data.images:
    if im.source != 'FILE':
        continue
    w, h = im.size   # (scale carga la imagen; leer im.pixels gasta mucha memoria)
    if max(w, h) > 1024:
        f = 1024 / max(w, h)
        print(f"[aula] textura {im.name}: {w}x{h} -> {int(w * f)}x{int(h * f)}")
        im.scale(max(1, int(w * f)), max(1, int(h * f)))
        im.pack()   # vuelve a empaquetar ya reducida (si no, el FBX lleva la original)

# ---- exportar ----
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
raiz = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
salida = args[0] if args else os.path.join(raiz, 'TallerInformatico', 'Assets', '_Juego', 'Escenario', 'Aula.fbx')
for o in sc.objects:
    o.select_set(o.type in {'MESH', 'EMPTY'})
bpy.ops.export_scene.fbx(
    filepath=salida, use_selection=True, object_types={'MESH', 'EMPTY'},
    apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
    use_mesh_modifiers=True, mesh_smooth_type='FACE', path_mode='COPY', embed_textures=True,
    bake_anim=False)
caras = sum(len(o.data.polygons) for o in sc.objects if o.type == 'MESH')
print(f"[aula] exportado {salida} ({caras} caras)")
