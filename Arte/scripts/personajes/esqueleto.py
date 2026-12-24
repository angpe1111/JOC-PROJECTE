# Pone el esqueleto a un personaje ya construido y pintado, con pesos calculados de sus propias formas.
# blender --background o/N_malla.blend --python esqueleto.py -- N nombre_en_el_juego carpeta_salida
import sys,os,shutil; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from cabezas import *; import cuerpos as cu, bpy, bmesh, mathutils; from pesos import pesos; from proporciones import Proporcion, CAB, PIV
n,P,SAL=sys.argv[sys.argv.index("--")+1:][:3]; AQ=os.path.dirname(os.path.abspath(__file__))+"/o/"; HU="mixamorig:"; C=cu.CUERPOS[n]; sc=bpy.context.scene; sc.render.fps=30; PR=Proporcion(n); T_,B_,C_,F_=[(lambda p,q=q: PR.junta(q,p)) for q in("tronco","brazo","cabeza","pie")]
POXE=os.environ.get("POXE",os.path.dirname(os.path.abspath(__file__))+"/../../Personajes/Poxe/Poxe.blend")
with bpy.data.libraries.load(POXE) as (a,b): b.objects=["Poxe_Rig"]
rig=b.objects[0]; sc.collection.objects.link(rig); rig.name=P+"_Rig"; rig.data.name=P+"_Rig"; rig["toon"]=1; rig["dedos"]=1; rig["cabeza"]=[float(CAB),float(PR.menton),float(PIV[1]),float(PIV[2])]; bpy.context.view_layer.objects.active=rig; rig.data.pose_position='REST'
if rig.animation_data: rig.animation_data_clear()
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
E0=[T_((0,-.12,.50)),T_((0,-.12,.60)),T_((0,-.12,.74)),T_((0,-.12,.90)),T_((0,-.11,1.20)),C_((0,-.12,1.34)),C_((0,-.12,1.66)),C_((0,-.12,1.98))]; J={h:(E0[i],E0[i+1]) for i,h in enumerate(("Hips","Spine","Spine1","Spine2","Neck","Head","HeadTop_End"))}; EJE={}
for s,L in((1,"Left"),(-1,"Right")):
    m=lambda p: (s*float(p[0]),float(p[1]),float(p[2])); K=[T_((.06,-.09,1.17))]+[B_(q) for q in((.235,-.085,1.13),(.350,-.090,.925),(.398,-.135,.705),(.400,-.150,.630))]
    for i,h in enumerate(("Shoulder","Arm","ForeArm","Hand")): J[L+h]=(m(K[i]),m(K[i+1]))
    K=[T_((.128,-.105,.50)),T_((.140,-.112,.315))]+[F_(q) for q in((.155,-.075,.125),(.185,-.235,.045),(.20,-.335,.035))]
    for i,h in enumerate(("UpLeg","Leg","Foot","ToeBase")): J[L+h]=(m(K[i]),m(K[i+1]))
    for f,q in [(f,d[0]) for f,d in cu.DEDOS.items()]+[("Thumb",cu.PULGAR)]:
        q=np.array([m(B_(x)) for x in q]); d0,d2=q[1]-q[0],q[3]-q[2]; ax=np.cross(d0/np.linalg.norm(d0),d2/np.linalg.norm(d2)) if f!="Thumb" else np.cross(q[3]-q[1],(-.45*s,1.,-.1)); ax/=np.linalg.norm(ax)
        for j in range(3): b=f"{L}Hand{f}{j+1}"; J[b]=(tuple(q[j]),tuple(q[j+1])); EJE[b]=ax
rig.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); E=rig.data.edit_bones
for b in E: b.use_connect=False
COLA=n=="Raul"                                                        # solo el lleva coleta
if COLA: K=[C_(q) for q in((0,.130,1.461),(0,.242,1.324),(0,.254,1.149),(0,.245,.951))]; J.update({f"Coleta{i+1}":(K[i],K[i+1]) for i in range(3)})
else:
    for i in(3,2,1): E.remove(E[f"{HU}Coleta{i}"])
for b in E:
    k=b.name.replace(HU,"")
    if k in J:
        z=b.z_axis.copy(); b.head,b.tail=J[k]
        if k in EJE: z=mathutils.Vector(np.cross(EJE[k],np.array(J[k][1])-np.array(J[k][0])))      # eje X = bisagra del dedo: girar en positivo lo cierra
        b.align_roll(z)
bpy.ops.object.mode_set(mode='OBJECT')
# ------------------------------------------------------------------------------------------------ pesos
def suaviza(M,E_,k):
    for _ in range(k):
        S=np.zeros_like(M); c=np.zeros(len(M))
        for a,b in((0,1),(1,0)): np.add.at(S,E_[:,a],M[E_[:,b]]); np.add.at(c,E_[:,a],1)
        M=.5*M+.5*np.where(c[:,None]>0,S/np.maximum(1,c)[:,None],M)
    return M
grupos={}
for o in [o for o in bpy.data.objects if o.type=='MESH']:
    p=np.empty(len(o.data.vertices)*3,F4); o.data.attributes["taller"].data.foreach_get("vector",p); p=p.reshape(-1,3); W=pesos(o["base"],p); nm=list(W); M=np.stack([W[b] for b in nm],1).astype(float)
    if o["base"] in("torso","pantalon","brazo","cabeza","capucha","guante","panuelo"): M=suaviza(M,np.array([e.vertices[:] for e in o.data.edges]),{"torso":8,"pantalon":4,"capucha":4}.get(o["base"],1))
    M[M<.012]=0; q=np.argsort(-M,1)[:,4:]; np.put_along_axis(M,q,0,1); t=M.sum(1,keepdims=True); assert (t>0).all(),(o.name,int((t<=0).sum())); M/=t
    for j,b in enumerate(nm):
        i=np.nonzero(M[:,j])[0]
        if len(i):
            g=o.vertex_groups.new(name=HU+b); [g.add([int(k)],float(M[k,j]),'REPLACE') for k in i]
    grupos.setdefault({"Cordones":"Zapatos","Sudadera":"Camiseta"}.get(o["parte"],o["parte"]),[]).append(o)
os.makedirs(SAL,exist_ok=True); shutil.copy(AQ+n+"_color.png",f"{SAL}/{P}_color.png"); img=bpy.data.images.load(f"{SAL}/{P}_color.png"); img.alpha_mode='CHANNEL_PACKED'; img.pack(); tot=0
for parte,L in grupos.items():
    bpy.ops.object.select_all(action='DESELECT'); [x.select_set(True) for x in L]; bpy.context.view_layer.objects.active=L[0]
    if len(L)>1: bpy.ops.object.join()
    o=L[0]; o.name=o.data.name=f"{P}_{parte}"; o.modifiers.clear(); o.modifiers.new("Armature",'ARMATURE').object=rig; o.parent=rig; o.matrix_parent_inverse=rig.matrix_world.inverted(); m=bpy.data.materials.new(o.name); m.use_nodes=True; o.data.materials.clear(); o.data.materials.append(m)
    b=next(x for x in m.node_tree.nodes if x.type=="BSDF_PRINCIPLED"); t=m.node_tree.nodes.new("ShaderNodeTexImage"); t.image=img; m.node_tree.links.new(t.outputs[0],b.inputs["Base Color"]); b.inputs["Roughness"].default_value=dict(Ojos=.18,Piel=.55,Pelo=.6,Extras=.45,Zapatos=.5,Guantes=.55).get(parte,.8); k=sum(len(f.vertices)-2 for f in o.data.polygons); tot+=k; print("PIEZA",o.name,k)
for k in("parte","base"):
    for o in bpy.data.objects:
        if k in o: del o[k]
for m in list(bpy.data.materials):
    if not m.users: bpy.data.materials.remove(m)
rig.data.pose_position='POSE'; bpy.ops.wm.save_as_mainfile(filepath=f"{SAL}/{P}.blend",copy=False,compress=True); print("ESQUELETO",P,"tris",tot)
