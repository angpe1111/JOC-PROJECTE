"""Exporta muebles sueltos del aula (Arte/Escenario/aulaversion1.blend) para usarlos como estaciones del juego.

Cada modelo sale en su propio FBX, en TallerInformatico/Assets/_Juego/Resources/ModelosEscenario/:
centrado en X/Z, apoyado en el suelo (Y = 0) y sin el giro que tenía en el aula.
Los materiales se renombran a "Prop_<nombre>" para no chocar con los del escenario.

Uso:  blender --background aulaversion1.blend --python exportar_props.py
No guarda el .blend: el original queda igual.
"""
import os, sys, bpy
from mathutils import Matrix, Vector

# (archivo, objetos que van juntos; el primero manda en el giro)
PROPS = [
    ('Prop_Reciclaje', ['Contenedor_Reciclaje.001']),
    ('Prop_Telefono',  ['Mesa_Telefono.001', 'Telefono.001']),
    ('Prop_Mostrador', ['Mostrador_Soporte.001']),
    ('Prop_Carrito',   ['Carrito_Piezas.001']),
    ('Prop_Caja',      ['Caja_Carton_Abierta.001']),
    # laboratorio
    ('Prop_Escritorio',    ['Mesa_Aula.001']),
    ('Prop_PuestoControl', ['Mesa_Puesto_Control.001']),
    ('Prop_SillaOficina',  ['Silla_Oficina.001']),
    ('Prop_Monitor',       ['Monitor_Lenovo.001']),
    ('Prop_Teclado',       ['Teclado.001']),
    ('Prop_Raton',         ['Raton.001']),
    ('Prop_TorrePC',       ['Torre_PC.001']),
    ('Prop_Pizarra',       ['Pizarra.001']),
    ('Prop_FuenteAgua',    ['Fuente_Agua.001']),
    ('Prop_Planta',        ['Planta.001']),
    ('Prop_ArmarioAlto',   ['Armario_Alto_Aula.001']),
    ('Prop_ArmarioBajo',   ['Armario_Bajo_Aula.001']),
    ('Prop_TV',            ['Television_CRT.001']),
    ('Prop_ESP32',         ['Placa_ESP32.001']),
    # almacén y muelle
    ('Prop_EstanteriaAlmacen', ['Estanteria_Almacen.001']),
    ('Prop_CajaCarton',    ['Caja_Carton.001']),
    ('Prop_CajaArchivo',   ['Caja_Archivo.001']),
    ('Prop_Pale',          ['Pale.001']),
    ('Prop_CajaServidor',  ['Caja_Servidor_Nuevo.001']),
    ('Prop_Bobina',        ['Bobina_Cable.001']),
]

aqui = os.path.dirname(os.path.abspath(__file__))
salida = os.path.normpath(os.path.join(aqui, '..', '..', 'TallerInformatico', 'Assets', '_Juego', 'Resources', 'ModelosEscenario'))
os.makedirs(salida, exist_ok=True)

def arbol(o):
    return [o] + [h for h in o.children_recursive if h.type == 'MESH']

colores = {}
for archivo, nombres in PROPS:
    raices = [bpy.data.objects[n] for n in nombres]
    # sacarlos de su padre (Muebles_Salas) sin moverlos
    for r in raices:
        mw = r.matrix_world.copy()
        r.parent = None
        r.matrix_world = mw
    # quitar el giro del primero, a todos por igual
    giro = Matrix.Rotation(-raices[0].matrix_world.to_euler().z, 4, 'Z')
    for r in raices:
        r.matrix_world = giro @ r.matrix_world
    bpy.context.view_layer.update()
    objetos = [x for r in raices for x in arbol(r)]
    pts = [x.matrix_world @ Vector(c) for x in objetos if x.type == 'MESH' for c in x.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    mover = Matrix.Translation(Vector((-(mn.x + mx.x) / 2, -(mn.y + mx.y) / 2, -mn.z)))
    for r in raices:
        r.matrix_world = mover @ r.matrix_world
    bpy.context.view_layer.update()

    # materiales con nombre propio y su color, para el juego
    for x in objetos:
        if x.type != 'MESH':
            continue
        for s in x.material_slots:
            m = s.material
            if not m:
                continue
            if not m.name.startswith('Prop_'):
                m.name = 'Prop_' + m.name.split('.')[0]
            bsdf = m.node_tree.nodes.get('Principled BSDF') if m.use_nodes and m.node_tree else None
            if bsdf:
                c = bsdf.inputs['Base Color'].default_value
                colores[m.name] = (tuple(round(v, 3) for v in c[:3]), round(bsdf.inputs['Metallic'].default_value, 2),
                                   round(bsdf.inputs['Roughness'].default_value, 2),
                                   round(bsdf.inputs['Emission Strength'].default_value, 2) if 'Emission Strength' in bsdf.inputs else 0)

    # giros y escalas metidos en la malla: cada pieza sale sin rotación propia
    # (si no, Unity pisaba ese giro al colocarla y el carrito salía tumbado)
    bpy.ops.object.select_all(action='DESELECT')
    for x in objetos:
        if x.data.users > 1:
            x.data = x.data.copy()
        x.select_set(True)
    bpy.context.view_layer.objects.active = objetos[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    ruta = os.path.join(salida, archivo + '.fbx')
    bpy.ops.export_scene.fbx(
        filepath=ruta, use_selection=True, object_types={'MESH'},
        apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
        use_mesh_modifiers=True, mesh_smooth_type='FACE', path_mode='COPY', embed_textures=True,
        bake_anim=False)
    caras = sum(len(x.data.polygons) for x in objetos if x.type == 'MESH')
    print(f"[props] {archivo}: {len(objetos)} piezas, {caras} caras, tamaño {tuple(round(v, 2) for v in (mx - mn))}")

for n, (c, met, rug, em) in sorted(colores.items()):
    print(f"[mat] {n} color={c} metal={met} rugosidad={rug} emision={em}")
