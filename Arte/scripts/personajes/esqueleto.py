# Pone el esqueleto a un personaje ya construido y pintado, con pesos calculados de sus propias formas.
# blender --background o/N_malla.blend --python esqueleto.py -- N nombre_en_el_juego carpeta_salida
import sys,os,shutil; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from cabezas import *; import cuerpos as cu, bpy, bmesh, mathutils
n,P,SAL=sys.argv[sys.argv.index("--")+1:][:3]; AQ=os.path.dirname(os.path.abspath(__file__))+"/o/"; HU="mixamorig:"; C=cu.CUERPOS[n]; sc=bpy.context.scene; sc.render.fps=30
POXE=os.environ.get("POXE",os.path.dirname(os.path.abspath(__file__))+"/../../Personajes/Poxe/Poxe.blend")
with bpy.data.libraries.load(POXE) as (a,b): b.objects=["Poxe_Rig"]
rig=b.objects[0]; sc.collection.objects.link(rig); rig.name=P+"_Rig"; rig.data.name=P+"_Rig"; rig["toon"]=1; rig["dedos"]=1; bpy.context.view_layer.objects.active=rig; rig.data.pose_position='REST'
if rig.animation_data: rig.animation_data_clear()
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
J={"Hips":((0,-.12,.50),(0,-.12,.60)),"Spine":((0,-.12,.60),(0,-.12,.74)),"Spine1":((0,-.12,.74),(0,-.12,.90)),"Spine2":((0,-.12,.90),(0,-.11,1.20)),"Neck":((0,-.11,1.20),(0,-.12,1.34)),"Head":((0,-.12,1.34),(0,-.12,1.66)),"HeadTop_End":((0,-.12,1.66),(0,-.12,1.98))}; EJE={}
for s,L in((1,"Left"),(-1,"Right")):
    m=lambda p: (s*float(p[0]),float(p[1]),float(p[2])); K=[(.06,-.09,1.17),(.235,-.085,1.13),(.350,-.090,.925),(.398,-.135,.705),(.400,-.150,.630)]
    for i,h in enumerate(("Shoulder","Arm","ForeArm","Hand")): J[L+h]=(m(K[i]),m(K[i+1]))
    K=[(.128,-.105,.50),(.140,-.112,.315),(.155,-.075,.125),(.185,-.235,.045),(.20,-.335,.035)]
    for i,h in enumerate(("UpLeg","Leg","Foot","ToeBase")): J[L+h]=(m(K[i]),m(K[i+1]))
    for f,q in [(f,d[0]) for f,d in cu.DEDOS.items()]+[("Thumb",cu.PULGAR)]:
        q=np.array([m(x) for x in q]); d0,d2=q[1]-q[0],q[3]-q[2]; ax=np.cross(d0/np.linalg.norm(d0),d2/np.linalg.norm(d2)) if f!="Thumb" else np.cross(q[3]-q[1],(-.45*s,1.,-.1)); ax/=np.linalg.norm(ax)
        for j in range(3): b=f"{L}Hand{f}{j+1}"; J[b]=(tuple(q[j]),tuple(q[j+1])); EJE[b]=ax
rig.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); E=rig.data.edit_bones
for b in E: b.use_connect=False
COLA=n=="Raul"                                                        # solo el lleva coleta
if COLA: J.update(Coleta1=((0,.130,1.461),(0,.242,1.324)),Coleta2=((0,.242,1.324),(0,.254,1.149)),Coleta3=((0,.254,1.149),(0,.245,.951)))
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
class Pesos(dict):
    def __init__(s,N): s.N=N
    def mas(s,b,w): s[b]=s.get(b,np.zeros(s.N))+w
def brazo_en(W,P,s,a,dedos=False):
    """reparte lo que es del brazo (a) entre hombro-codo-muneca y, si toca, los dedos"""
    S,E_,H=cu.S_,cu.E_,cu.W_; Q=np.abs(P*V(1,0,0))+P*V(0,1,1); u=lambda x,y:(y-x)/np.linalg.norm(y-x); dc=u(S,E_)+u(E_,H); dc/=np.linalg.norm(dc); co=paso((Q-E_)@dc,-.055,.055); mu=paso((Q-H)@u(E_,H),-.030,.026); L=lambda b,w: (W.mas("Left"+b,w*(s>0)),W.mas("Right"+b,w*(s<0)))
    L("Arm",a*(1-co)); L("ForeArm",a*co*(1-mu)); m_=a*co*mu
    if not dedos: L("Hand",m_); return
    best=np.full(len(P),9.); reparto=[(np.zeros(len(P),int),np.zeros((len(P),3)))]; quien=np.zeros(len(P),int); R=np.zeros((len(P),3)); D=[(f,d[0],d[1]) for f,d in cu.DEDOS.items()]+[("Thumb",cu.PULGAR,.0245)]
    for i,(f,q,r) in enumerate(D):
        d=np.full(len(P),9.)
        for j in range(3): d=np.minimum(d,cono(Q,q[j],q[j+1],r,r))
        w=np.zeros((len(P),3)); g=[]
        for j in range(3):                                             # cuanto ha pasado ya de cada nudillo, por el plano que parte el angulo
            k=(q[j+1]-q[j])/np.linalg.norm(q[j+1]-q[j]); pv=(q[j]-q[j-1])/np.linalg.norm(q[j]-q[j-1]) if j else k; v=k+pv; v=v/np.linalg.norm(v); an=(.017,.011,.010)[j] if f!="Thumb" else (.026,.013,.011)[j]; g.append(paso((Q-q[j])@v,-an,an))
        g[1]=g[1]*(g[0]>.5); g[2]=g[2]*(g[1]>.5); w[:,0]=g[0]*(1-g[1]); w[:,1]=g[1]*(1-g[2]); w[:,2]=g[2]
        m=d<best; best=np.where(m,d,best); quien=np.where(m,i,quien); R=np.where(m[:,None],w,R)
    cerca=1-paso(best,.012,.034); 
    for i,(f,q,r) in enumerate(D):
        for j in range(3): L(f"Hand{f}{j+1}",m_*(quien==i)*R[:,j]*cerca)
    L("Hand",m_*(1-R.sum(1)*cerca))
def tronco_en(W,P,r):
    x,z=np.abs(P[:,0]),P[:,2]; s=P[:,0]>=0; cl=paso(x,.09,.20)*paso(z,1.04,1.14)*.55; W.mas("LeftShoulder",r*cl*s); W.mas("RightShoulder",r*cl*~s); r=r*(1-cl); c1,c2,c3=paso(z,.54,.68),paso(z,.68,.80),paso(z,.84,.98); W.mas("Hips",r*(1-c1)); W.mas("Spine",r*c1*(1-c2)); W.mas("Spine1",r*c2*(1-c3)); W.mas("Spine2",r*c3)
def pierna_en(W,P):
    x,y,z=np.abs(P[:,0]),P[:,1],P[:,2]; s=P[:,0]>=0; ka=paso(-z,-.360,-.270); pi_=.35*paso(-z,-.150,-.095); hip=paso(z+.25*np.abs(y+.10),.47,.62); med=.5+.5*paso(x,0,.045); mus=(1-hip)*(1-ka)
    for L,q in(("Left",s),("Right",~s)): W.mas(L+"UpLeg",mus*np.where(q,med,1-med)); W.mas(L+"Leg",(1-hip)*ka*(1-pi_)*q); W.mas(L+"Foot",(1-hip)*ka*pi_*q)
    W.mas("Hips",hip)
FT=(cu.sudadera if C["tipo"]=="sudadera" else lambda f,m: cu.torso_camiseta(f,m,cuello=C.get("cuello",(.124,.120)),hem=C.get("hem",.585)))(C["torso"],C["manga"]).U; PIE=cu.Pie(**C["pie"])
def pesos(base,P):
    W=Pesos(len(P)); x,y,z=np.abs(P[:,0]),P[:,1],P[:,2]; s=np.where(P[:,0]>=0,1,-1); u=np.ones(len(P))
    if base=="cabeza":
        r=np.hypot(x,y+.127); zz=z+.9*np.maximum(0,r-.108); h=paso(zz,1.225,1.335); c=paso(-z,-1.235,-1.150); W.mas("Head",h); W.mas("Neck",(1-h)*(1-c)); W.mas("Spine2",(1-h)*c)
    elif base in("ojo","pelo","gafas","aro","auricular","goma"): W.mas("Head",u)
    elif base=="coleta": k0=paso(np.linalg.norm(P-V(0,.130,1.461),axis=1),.015,.075); k1=paso(-z,-1.390,-1.258); k2=paso(-z,-1.215,-1.083); W.mas("Head",1-k0); W.mas("Coleta1",k0*(1-k1)); W.mas("Coleta2",k0*k1*(1-k2)); W.mas("Coleta3",k0*k1*k2)
    elif base=="panuelo": k=.60*paso(z,1.20,1.34); W.mas("Neck",k); W.mas("Spine2",1-k)
    elif base=="guante": brazo_en(W,P,s,u,True)
    elif base in("cordon","ojal"): tronco_en(W,P,u)
    elif base=="brazo": brazo_en(W,P,s,u,True)
    elif base in("manga","larga"): brazo_en(W,P,s,u)
    elif base=="reloj": W.mas("RightForeArm",u)
    elif base=="torso":
        dt,dm=FT(P.astype(F4),True); an=np.interp(z,[.80,.90,.98,1.06,1.18],[.012,.030,.050,.068,.085]); a=paso(dt-dm,-an,an); a=a*paso(x,.12,.17); brazo_en(W,P,s,a); tronco_en(W,P,1-a)
    elif base=="interior": tronco_en(W,P,u)
    elif base=="capucha": k=.50*paso(z,1.22,1.36); W.mas("Neck",k); dt,dm=FT(P.astype(F4),True); cl=(1-k)*paso(x,.13,.21)*(1-paso(z,1.14,1.24))*.35; W.mas("LeftShoulder",cl*(s>0)); W.mas("RightShoulder",cl*(s<0)); W.mas("Spine2",(1-k)-cl)
    elif base in("pantalon","cinta"): pierna_en(W,P)
    elif base in("zapato","cordones"):
        l=PIE.loc((np.abs(P*V(1,0,0))+P*V(0,1,1)).astype(F4)); d=paso(l[:,0],PIE.L*.58,PIE.L*.74); a=.45*paso(z,.150,.205)
        for L,q in(("Left",s>0),("Right",s<0)): W.mas(L+"ToeBase",d*q); W.mas(L+"Foot",(1-d)*(1-a)*q); W.mas(L+"Leg",(1-d)*a*q)
    else: raise SystemExit("sin pesos para "+base)
    return W
def suaviza(M,E_,k):
    for _ in range(k):
        S=np.zeros_like(M); c=np.zeros(len(M))
        for a,b in((0,1),(1,0)): np.add.at(S,E_[:,a],M[E_[:,b]]); np.add.at(c,E_[:,a],1)
        M=.5*M+.5*np.where(c[:,None]>0,S/np.maximum(1,c)[:,None],M)
    return M
grupos={}
for o in [o for o in bpy.data.objects if o.type=='MESH']:
    p=np.array([o.matrix_world@v.co for v in o.data.vertices],F4); W=pesos(o["base"],p); nm=list(W); M=np.stack([W[b] for b in nm],1).astype(float)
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
