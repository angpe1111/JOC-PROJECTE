import sys,os,time; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from cabezas import *; import bpy,mathutils,math
a=sys.argv[sys.argv.index("--")+1:]; sal=os.path.dirname(os.path.abspath(__file__))+"/o"
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; sc.render.engine="BLENDER_WORKBENCH"; sh=sc.display.shading; sh.light="STUDIO"; sh.color_type="OBJECT"; sh.show_cavity=True; sh.cavity_type="BOTH"; sh.curvature_ridge_factor=.8; sh.curvature_valley_factor=1.0; sc.view_settings.view_transform="Standard"; sc.render.resolution_x=430; sc.render.resolution_y=520
sc.world=bpy.data.worlds.new("w"); sc.world.color=(.9,.9,.9)
cam=bpy.data.cameras.new("c"); cam.type="ORTHO"; co=bpy.data.objects.new("c",cam); sc.collection.objects.link(co); sc.camera=co
def pon(p,q,n,col):
    m=bpy.data.meshes.new(n); m.from_pydata(p.tolist(),[],q.tolist()); m.polygons.foreach_set("use_smooth",[True]*len(m.polygons)); o=bpy.data.objects.new(n,m); o.color=col; sc.collection.objects.link(o); return o
for n in a:
    t=time.time(); C=Cabeza(n); p,q=malla(C.piel,(-.36,-.50,-.16),(.36,.30,.68),.004); obs=[pon(p,q,n,(.80,.62,.50,1))]
    c,r=C.globo()
    for sx in(-1,1):
        bpy.ops.mesh.primitive_uv_sphere_add(radius=r,location=(c[0]*sx,c[1],c[2]),segments=32,ring_count=16); o=bpy.context.object; o.color=(1,1,1,1); bpy.ops.object.shade_smooth(); obs.append(o)
        bpy.ops.mesh.primitive_uv_sphere_add(radius=.027,location=(c[0]*sx,c[1]-r+.0245,c[2]),segments=24,ring_count=12); o=bpy.context.object; o.color=(.2,.1,.05,1); obs.append(o)
    print("MALLA",n,len(p),round(time.time()-t,1),"ojo",c.round(3),"punta",C.punta.round(3))
    for j,(ex,rz) in enumerate(((90,0),(90,17 if n=="Clement" else -9),(88,45),(90,90))):
        co.rotation_euler=(math.radians(ex),0,math.radians(rz)); co.location=mathutils.Vector((0,-.06,.28))+co.rotation_euler.to_matrix()@mathutils.Vector((0,0,3)); cam.ortho_scale=.80; sc.render.filepath=f"{sal}/cab_{n}_{j}.png"; bpy.ops.render.render(write_still=True)
    for o in obs: bpy.data.objects.remove(o)
