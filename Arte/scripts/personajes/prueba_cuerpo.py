import sys,os,time; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from cabezas import *; import cuerpos as cu; import bpy,mathutils,math
a=sys.argv[sys.argv.index("--")+1:]; sal=os.path.dirname(os.path.abspath(__file__))+"/o"
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; sc.render.engine="BLENDER_WORKBENCH"; sh=sc.display.shading; sh.light="STUDIO"; sh.color_type="OBJECT"; sh.show_cavity=True; sh.cavity_type="BOTH"; sh.curvature_ridge_factor=.8; sh.curvature_valley_factor=1.0; sc.view_settings.view_transform="Standard"; sc.render.resolution_x=520; sc.render.resolution_y=760
sc.world=bpy.data.worlds.new("w"); sc.world.color=(.9,.9,.9)
cam=bpy.data.cameras.new("c"); cam.type="ORTHO"; co=bpy.data.objects.new("c",cam); sc.collection.objects.link(co); sc.camera=co
COL=dict(Piel=(.80,.60,.48,1),Camiseta=(.25,.33,.30,1),Sudadera=(.33,.34,.37,1),Pantalon=(.42,.24,.22,1),Zapatos=(.5,.5,.48,1),Cordones=(.85,.82,.76,1),Extras=(.85,.80,.70,1),Mangas=(.15,.22,.4,1),Panuelo=(.85,.33,.12,1),Guantes=(.20,.21,.22,1))
def pon(p,q,n,col):
    m=bpy.data.meshes.new(n); m.from_pydata(p.tolist(),[],q.tolist()); m.polygons.foreach_set("use_smooth",[True]*len(m.polygons)); o=bpy.data.objects.new(n,m); o.color=col; sc.collection.objects.link(o); return o
for n in a:
    t0=time.time(); C=Cabeza(n); obs=[]; p,q=malla(C.piel,(-.36,-.50,-.16),(.36,.30,.68),.0045); obs.append(pon(p+cu.DZ,q,n,COL["Piel"])); c,r=C.globo()
    for sx in(-1,1):
        bpy.ops.mesh.primitive_uv_sphere_add(radius=r,location=V(c[0]*sx,c[1],c[2])+cu.DZ,segments=32,ring_count=16); o=bpy.context.object; o.color=(1,1,1,1); bpy.ops.object.shade_smooth(); obs.append(o)
        bpy.ops.mesh.primitive_uv_sphere_add(radius=.027,location=V(c[0]*sx,c[1]-r+.0245,c[2])+cu.DZ,segments=24,ring_count=12); o=bpy.context.object; o.color=(.2,.1,.05,1); obs.append(o)
    T=[]
    for nm,parte,f,(lo,hi),h,esp in cu.piezas(n):
        t=time.time(); p,q=malla(f,lo,hi,h); T.append(f"{nm} {len(p)} {time.time()-t:.1f}"); obs.append(pon(p,q,nm,COL[parte]))
        if esp: obs.append(pon(p*V(-1,1,1),q[:,::-1],nm+"2",COL[parte]))
    print("CUERPO",n,round(time.time()-t0,1),"; ".join(T))
    for j,(ex,rz,z,s) in enumerate(((88,0,.98,2.12),(88,35,.98,2.12),(88,90,.98,2.12),(88,180,.98,2.12))):
        co.rotation_euler=(math.radians(ex),0,math.radians(rz)); co.location=mathutils.Vector((0,-.10,z))+co.rotation_euler.to_matrix()@mathutils.Vector((0,0,3)); cam.ortho_scale=s; sc.render.filepath=f"{sal}/cu_{n}_{j}.png"; bpy.ops.render.render(write_still=True)
    for o in obs: bpy.data.objects.remove(o)
