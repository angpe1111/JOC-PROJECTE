import sys,os,time; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from cabezas import *; import pelo,pelo_raul,bpy,mathutils,math
n=sys.argv[sys.argv.index("--")+1]; sal=os.path.dirname(os.path.abspath(__file__))+"/o"; t0=time.time()
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; sc.render.engine="BLENDER_EEVEE"; sc.eevee.taa_render_samples=16; sc.view_settings.view_transform="Standard"; sc.render.resolution_x=560; sc.render.resolution_y=600; w=bpy.data.worlds.new("w"); sc.world=w; w.color=(.42,.43,.46)
for a,e in(((50,0,30),2.4),((60,0,-60),.9),((60,0,200),1.1)): l=bpy.data.lights.new("l","SUN"); l.energy=e; o=bpy.data.objects.new("l",l); o.rotation_euler=[math.radians(x) for x in a]; sc.collection.objects.link(o)
def pon(p,q,nm,col=None):
    m=bpy.data.meshes.new(nm); m.from_pydata(p.tolist(),[],[list(map(int,f)) for f in q]); m.polygons.foreach_set("use_smooth",[True]*len(m.polygons)); o=bpy.data.objects.new(nm,m); sc.collection.objects.link(o); ma=bpy.data.materials.new(nm); ma.use_nodes=True; b=next(x for x in ma.node_tree.nodes if x.type=="BSDF_PRINCIPLED"); b.inputs["Roughness"].default_value=.5; o.data.materials.append(ma)
    if isinstance(col,tuple): b.inputs["Base Color"].default_value=(*col,1)
    else:
        at=m.color_attributes.new("c","BYTE_COLOR","POINT"); at.data.foreach_set("color_srgb",np.concatenate([col,np.ones((len(col),1),F4)],1).ravel()); nd=ma.node_tree.nodes.new("ShaderNodeVertexColor"); nd.layer_name="c"; ma.node_tree.links.new(nd.outputs[0],b.inputs["Base Color"])
    return o
C=Cabeza(n); p,q=malla(C.piel,(-.36,-.50,-.16),(.36,.30,.68),.005); pon(p,q,"piel",(.72,.40,.27)); c,r=C.globo()
for sx in(-1,1):
    for rr,dy,col in((r,0,(.9,.9,.9)),(.026,-r+.0235,(.05,.02,.01))): bpy.ops.mesh.primitive_uv_sphere_add(radius=rr,location=V(c[0]*sx,c[1]+dy,c[2]),segments=24,ring_count=12); o=bpy.context.object; ma=bpy.data.materials.new("o"); ma.use_nodes=True; next(x for x in ma.node_tree.nodes if x.type=="BSDF_PRINCIPLED").inputs["Base Color"].default_value=(*col,1); o.data.materials.append(ma)
h=pelo.HACE[n](C); v,f,u,a=h.junta(); pon(v,f,"pelo",pelo.color(a,None,v,pelo.PALETA[n]))
if n+".coleta" in pelo.HACE: h2=pelo.HACE[n+".coleta"](C); v2,f2,u2,a2=h2.junta(); pon(v2,f2,"coleta",pelo.color(a2,None,v2,pelo.PALETA[n+".coleta"])); bpy.ops.mesh.primitive_torus_add(location=pelo_raul.GOMA,major_radius=.044,minor_radius=.0145,rotation=mathutils.Vector(pelo_raul.EJE_).to_track_quat("Z","Y").to_euler()); f=f+f2; h.M+=h2.M
cam=bpy.data.cameras.new("c"); cam.type="ORTHO"; cam.ortho_scale=.80 if n!="Raul" else 1.12; co=bpy.data.objects.new("c",cam); sc.collection.objects.link(co); sc.camera=co; yaw=float(h.D.x[0]) if h.D else 0
for j,rz in enumerate((yaw,40,90,-60,180)):
    co.rotation_euler=(math.radians(88),0,math.radians(rz)); co.location=mathutils.Vector((0,-.05,.32 if n!="Raul" else .16))+co.rotation_euler.to_matrix()@mathutils.Vector((0,0,3)); sc.render.filepath=f"{sal}/pe_{n}_{j}.png"; bpy.ops.render.render(write_still=True)
print("PELO",n,"mechones",len(h.M),"tris",sum(len(x)-2 for x in f),round(time.time()-t0,1))
