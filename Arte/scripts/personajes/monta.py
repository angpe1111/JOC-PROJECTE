# junta malla y pintura y saca vistas. blender -b --python monta.py -- Nombre [solo cabeza]
import bpy,sys,os,math,mathutils
n=sys.argv[sys.argv.index("--")+1]; S=os.path.dirname(os.path.abspath(__file__))+"/o/"; bpy.ops.wm.open_mainfile(filepath=S+n+"_malla.blend",load_ui=False); sc=bpy.context.scene
im=bpy.data.images.load(S+n+"_color.png"); im.alpha_mode="CHANNEL_PACKED"; BR=dict(Piel=.52,Ojos=.12,Pelo=.45,Extras=.35,Zapatos=.6,Cordones=.8,Guantes=.55); mats={}
for o in [o for o in bpy.data.objects if o.type=="MESH"]:
    p=o["parte"]
    if p not in mats:
        m=bpy.data.materials.new(p); m.use_nodes=True; b=next(x for x in m.node_tree.nodes if x.type=="BSDF_PRINCIPLED"); t=m.node_tree.nodes.new("ShaderNodeTexImage"); t.image=im; m.node_tree.links.new(t.outputs[0],b.inputs["Base Color"]); b.inputs["Roughness"].default_value=BR.get(p,.85); b.inputs["Specular IOR Level"].default_value=.35; mats[p]=m
    o.data.materials.clear(); o.data.materials.append(mats[p])
w=bpy.data.worlds.new("w"); sc.world=w; w.color=(.42,.43,.46)
for a,e in(((50,0,30),2.4),((60,0,-60),.9),((60,0,200),1.1)):
    l=bpy.data.lights.new("l","SUN"); l.energy=e; o=bpy.data.objects.new("l",l); o.rotation_euler=[math.radians(x) for x in a]; sc.collection.objects.link(o)
c=bpy.data.cameras.new("c"); c.type="ORTHO"; co=bpy.data.objects.new("c",c); sc.collection.objects.link(co); sc.camera=co
sc.render.engine="BLENDER_EEVEE"; sc.eevee.taa_render_samples=24; sc.view_settings.view_transform="Standard"; sc.render.resolution_x=500; sc.render.resolution_y=680
for j,(ex,rz,z,s) in enumerate(((88,0,.98,2.10),(88,35,.98,2.10),(88,180,.98,2.10),(88,0,1.60,.88),(88,38,1.60,.88),(88,90,1.60,.88))):
    co.rotation_euler=(math.radians(ex),0,math.radians(rz)); co.location=mathutils.Vector((0,-.10,z))+co.rotation_euler.to_matrix()@mathutils.Vector((0,0,5)); c.ortho_scale=s; sc.render.filepath=f"{S}{n}_v{j}.png"; bpy.ops.render.render(write_still=True)
print("MONTADO",n)
