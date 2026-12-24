# Construye un personaje completo: mallas, relieve del boceto, UV y oclusion. blender --background --python construye.py -- Nombre
import sys,os,time; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from pintura import *; import bpy,bmesh,mathutils,math; from proporciones import Proporcion
n=sys.argv[sys.argv.index("--")+1]; sal=AQ; t0=time.time(); LOG=[]
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
C=Cabeza(n); M=Muestra(True); PJ=globals().get(n) or Albert; pj=PJ(); pj.cp=cu.CUERPOS[n]["pantalon"]; DZ=cu.DZ; PR=Proporcion(n)
TRI=dict(cabeza=12000,brazo=3300,torso=8200,capucha=2600,interior=300,manga=1500,larga=1300,pantalon=5200,zapato=1700,cordones=1100,pelo=7000,panuelo=2300,guante=2300,gafas=1400,ojo=0,aro=0)
ESC=dict(cabeza=1.90,ojo=3.1,brazo=1.05,torso=1.08,manga=.95,larga=.8,pantalon=.74,zapato=.85,cordones=.45,interior=.35,capucha=.95,pelo=1.2,gafas=.6,aro=.5,auricular=.7,reloj=.8,panuelo=1.15,guante=1.05,goma=.5,cordon=.55,ojal=.45,coleta=.85)
if n=="Raul": ESC.update(pelo=.87,coleta=.80,torso=1.2)
OBS=[]; LARGO=dict(interior=.09)
ATR={}; UVS={}
def derecho(P,F):
    """cada trozo suelto, con las caras hacia fuera (Unity no pinta las que miran hacia dentro)"""
    P=np.asarray(P,float); T=[(f[0],f[i],f[i+1]) for f in F for i in range(1,len(f)-1)]; de=np.array([i for i,f in enumerate(F) for _ in range(len(f)-2)]); T=np.array(T); e=np.concatenate([T[:,[0,1]],T[:,[1,2]]]); lab=np.arange(len(P))
    while True:
        m=np.minimum(lab[e[:,0]],lab[e[:,1]]); nl=lab.copy(); np.minimum.at(nl,e[:,0],m); np.minimum.at(nl,e[:,1],m); nl=nl[nl]
        if (nl==lab).all(): break
        lab=nl
    _,inv=np.unique(lab[T[:,0]],return_inverse=True); c=np.stack([np.bincount(inv,P[T].mean(1)[:,k])/np.bincount(inv) for k in range(3)],1)[inv]; a,b,d=[P[T[:,k]]-c for k in range(3)]; mal=np.bincount(inv,(a*np.cross(b,d)).sum(1))<0; g=np.zeros(len(F),bool); g[de]=mal[inv]
    return [tuple(f)[::-1] if x else tuple(f) for f,x in zip(F,g)]
def objeto(nombre,parte,V_,F_,tris=0,suave=True,uv=None,atr=None):
    if not tris and uv is None: F_=derecho(V_,F_)
    if atr is not None: ATR[nombre]=atr
    m=bpy.data.meshes.new(nombre); m.from_pydata(V_.tolist(),[],[list(map(int,f)) for f in F_]); m.update(); o=bpy.data.objects.new(nombre,m); sc.collection.objects.link(o); o["parte"]=parte; o["base"]=nombre.split(".")[0]
    bpy.context.view_layer.objects.active=o
    if uv is not None: UVS[nombre]=1; m.uv_layers.new(name="UVMap").data.foreach_set("uv",np.array([c for f in uv for c in f],F4).ravel())
    if tris and len(F_)*2>tris: d=o.modifiers.new("d","DECIMATE"); d.ratio=tris/(len(F_)*2); d.use_collapse_triangulate=True; bpy.ops.object.modifier_apply(modifier="d")
    if tris:                       # sin triangulos larguiruchos: se doblan mejor y no hacen rayas
        bm=bmesh.new(); bm.from_mesh(o.data)
        for _ in range(3):
            L_=[e for e in bm.edges if e.calc_length()>LARGO.get(nombre,.042)]
            if not L_: break
            bmesh.ops.subdivide_edges(bm,edges=L_,cuts=1); bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>3])
        bm.to_mesh(o.data); bm.free()
    m=o.data; m.polygons.foreach_set("use_smooth",[suave]*len(m.polygons)); OBS.append(o); return o
def deforma(o):
    """de las medidas de taller a las finales. Las de taller se guardan: con ellas se pinta y se reparten los pesos"""
    m=o.data; P=np.empty(len(m.vertices)*3,F4); m.vertices.foreach_get("co",P); m.attributes.new("taller","FLOAT_VECTOR","POINT").data.foreach_set("vector",P); m.vertices.foreach_set("co",PR.malla(o["base"],P.reshape(-1,3)).astype(F4).ravel()); m.update()
    if o["base"]=="pantalon":                     # las piernas se alargan: mas anillos para que doblen bien
        bm=bmesh.new(); bm.from_mesh(m)
        for _ in range(3):
            L_=[e for e in bm.edges if e.calc_length()>.044]
            if not L_: break
            bmesh.ops.subdivide_edges(bm,edges=L_,cuts=1); bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>3])
        bm.to_mesh(m); bm.free(); m.polygons.foreach_set("use_smooth",[True]*len(m.polygons)); m.update()
def taller(m): P=np.empty(len(m.vertices)*3,F4); m.attributes["taller"].data.foreach_get("vector",P); return P.reshape(-1,3)
def normales(p,q):
    a=p[q]; g=np.cross(a[:,2]-a[:,0],a[:,3]-a[:,1]); N=np.zeros_like(p); [np.add.at(N,q[:,i],g) for i in range(4)]; return N/np.maximum(norma(N),1e-9)[:,None]
def refleja(o,nombre):
    p=np.array([v.co for v in o.data.vertices],F4)*V(-1,1,1); f=[list(q.vertices)[::-1] for q in o.data.polygons]; return objeto(nombre,o["parte"],p,f)
def con_relieve(p,q,fn,fuerza,tope=.007,suav=2):
    N=normales(p,q); h=fn(p,N); 
    if h is None: return p
    for _ in range(suav):                                     # alisa un poco el relieve por la malla
        s=np.zeros(len(p),F4); c=np.zeros(len(p),F4)
        for i in range(4): np.add.at(s,q[:,i],h[q[:,i-1]]+h[q[:,(i+1)%4]]); np.add.at(c,q[:,i],2)
        h=h*.4+.6*s/np.maximum(c,1)
    return p+N*np.clip(h*fuerza,-tope,tope)[:,None]
# ---- cabeza
CA=Cara(n,C) if n in("Clement","Albert") else None
p,q=malla(C.piel,(-.36,-.50,-.17),(.36,.30,.68),.0036)
if CA:
    def rel(P,N):
        P=P.astype(F4); h=CA(P,N,M,np.zeros(len(P),F4)); c,r=C.globo(); Q=P.copy(); Q[:,0]=np.abs(Q[:,0]); return h*paso(norma(Q-c),r*1.15,r*1.5)*(P[:,2]>0)
    p=con_relieve(p,q,rel,.030,.0045)
    if n=="Albert":
        import barba; gb=lambda P,N: barba.grosor(CA,P.astype(F4),N); p=con_relieve(p,q,gb,1.,.02,4)
o=objeto("cabeza","Piel",p+DZ,q,TRI["cabeza"]); c,r=C.globo()
for sx,k in((1,""),(-1,".d")):       # ojos: casquete limpio
    a=np.linspace(0,1.75,15)[1:]; b=np.linspace(0,2*np.pi,29)[:-1]; P=[(0,-r,0)]+[(r*np.sin(x)*np.cos(y),-r*np.cos(x),r*np.sin(x)*np.sin(y)) for x in a for y in b]; F=[(0,1+(j+1)%28,1+j) for j in range(28)]+[(1+i*28+j,1+i*28+(j+1)%28,1+(i+1)*28+(j+1)%28,1+(i+1)*28+j) for i in range(13) for j in range(28)]
    objeto("ojo"+k,"Ojos",np.array(P,F4)+V(c[0]*sx,c[1],c[2])+DZ,F)
LOG.append(f"cabeza {time.time()-t0:.1f}")
# ---- cuerpo
for nm,parte,f,(lo,hi),h,esp in cu.piezas(n):
    p,q=malla(f,lo,hi,h); fn=getattr(pj,nm,None)
    if fn and nm in("torso","manga","pantalon","brazo"):
        fz={"torso":.050,"manga":.075,"pantalon":.055,"brazo":.02}[nm]; p=con_relieve(p,q,lambda P,N:fn(P,N,M),fz,.009)
    o=objeto(nm,parte,p,q,TRI.get(nm,1500))
    if esp: refleja(o,nm+".d")
from extras import tubo,suave
P_=[];F_=[]
for k in cu.cordones(n): a,f=tubo(suave(k,max(4,int(np.linalg.norm(np.diff(k,axis=0),axis=1).sum()/.0095))),.0066,7,False,(V(0,0,1),.78)); F_+=[tuple(i+sum(len(x) for x in P_) for i in q) for q in f]; P_.append(a)
refleja(objeto("cordones","Cordones",np.concatenate(P_),F_),"cordones.d")
LOG.append(f"cuerpo {time.time()-t0:.1f}")
# ---- extras y pelo (cada personaje)
import extras; extras.pon(n,C,objeto,refleja)
LOG.append(f"extras {time.time()-t0:.1f}")
# ---- UV: cada pieza por separado y todo empaquetado junto
for o in OBS:
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; m=o.data; b=o["base"]; antes=b in("ojo","cabeza")        # estas dos se despliegan con las medidas de taller
    if not antes: deforma(o)
    if not m.uv_layers: m.uv_layers.new(name="UVMap")
    if o.name in UVS: pass
    elif b=="ojo":
        c0=np.array([v.co for v in m.vertices]).mean(0); cx=c[0]*(1 if m.vertices[0].co.x>0 else -1); uv=m.uv_layers[0].data
        for l in m.loops: v=np.array(m.vertices[l.vertex_index].co)-np.array((cx,c[1],c[2]))-DZ; g=np.arccos(np.clip(-v[1]/r,-1,1)); w=np.array([v[0],v[2]]); w=w/max(1e-9,np.linalg.norm(w))*g*r; uv[l.index].uv=(w[0]+.5,w[1]+.5)
    else:
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
        if b=="cabeza":     # una sola piel: costura por la nuca; las orejas aparte
            bm=bmesh.from_edit_mesh(m); w_=np.array([v.co for v in bm.verts],F4)-DZ; Q=np.abs(w_*V(1,0,0))+w_*V(0,1,1); co,back,e2,nn=C.m_oreja; do=C.oreja(Q.astype(F4)); ore=(do<.004)&(((Q-co)@nn)>-.012); bm.verts.ensure_lookup_table()
            cue=w_[:,2]<-.035; zona=np.where(ore,1,np.where(cue,2,0)); zf={f_.index:int(np.median([zona[v.index] for v in f_.verts])) for f_ in bm.faces}
            for e in bm.edges:
                l=[zf[f_.index] for f_ in e.link_faces]; x=[v.co.x for v in e.verts]; e.seam=bool((len(l)==2 and l[0]!=l[1]) or (min(x)<0<=max(x) and e.verts[0].co.y-DZ[1]>-.02 and (e.verts[0].co.z-DZ[2])<.62))
            bmesh.update_edit_mesh(m); bpy.ops.uv.unwrap(method='ANGLE_BASED',margin=.002); bpy.ops.mesh.select_all(action='DESELECT'); bm=bmesh.from_edit_mesh(m); bm.faces.ensure_lookup_table()
            for f_ in bm.faces: f_.select=zf[f_.index]==1
            bm.select_flush(True); bmesh.update_edit_mesh(m); bpy.ops.uv.smart_project(angle_limit=math.radians(60),island_margin=.004); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); LOG.append(f'uvcab {time.time()-t0:.1f}')
        else: bpy.ops.uv.smart_project(angle_limit=math.radians(70),island_margin=.004,area_weight=.6)
        bpy.ops.object.mode_set(mode='OBJECT')
    if antes: deforma(o)
    # misma densidad para todos: escala segun area
    uv=np.zeros(len(m.loops)*2,F4); m.uv_layers[0].data.foreach_get("uv",uv); uv=uv.reshape(-1,2); A3=sum(f_.area for f_ in m.polygons); A2=0
    for f_ in m.polygons:
        u=uv[list(f_.loop_indices)]; A2+=abs(np.sum(u[:,0]*np.roll(u[:,1],-1)-u[:,1]*np.roll(u[:,0],-1)))/2
    uv*=math.sqrt(A3/max(A2,1e-9))*ESC.get(b,1.); m.uv_layers[0].data.foreach_set("uv",uv.ravel())
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in OBS]; bpy.context.view_layer.objects.active=OBS[0]
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); LOG.append(f'antes {time.time()-t0:.1f}'); bpy.ops.uv.pack_islands(rotate=True,rotate_method='CARDINAL',margin=.0022,margin_method='FRACTION',shape_method='AABB'); bpy.ops.object.mode_set(mode='OBJECT')
LOG.append(f"uv {time.time()-t0:.1f}")
# ---- oclusion por vertice con rayos
from mathutils.bvhtree import BVHTree
VV=[];FF=[];k=0
for o in OBS:
    if o["base"]=="cordones": continue
    VV+=[v.co.copy() for v in o.data.vertices]; FF+=[[i+k for i in f.vertices] for f in o.data.polygons]; k+=len(o.data.vertices)
T=BVHTree.FromPolygons(VV,FF); rng=np.random.default_rng(1); D=rng.normal(size=(26,3)); D/=np.linalg.norm(D,axis=1)[:,None]; D=[mathutils.Vector(d) for d in D]; geo=dict(V=[],N=[],F=[],UV=[],pi=[],AO=[],AT=[]); nombres=[]; k=0
for j,o in enumerate(OBS):
    m=o.data; nombres.append((o.name,o["parte"])); ao=[]
    for v in m.vertices:
        nn=v.normal; s=w=0; ori=v.co+nn*.004
        for d in D:
            c_=d.dot(nn); dd=d if c_>0 else -d; c_=abs(c_)+.15; h=T.ray_cast(ori,dd,.30)[3]; w+=c_; s+=c_*(1 if h is None else min(1,h/.30)**.7)
        ao.append(s/w)
    m.calc_loop_triangles(); uv=m.uv_layers[0].data
    geo["AT"].append(ATR.get(o.name,np.zeros((len(m.vertices),6),F4))); geo["V"].append(taller(m)); geo["N"].append(np.array([v.normal for v in m.vertices],F4)); geo["AO"].append(np.array(ao,F4))
    geo["F"].append(np.array([t.vertices for t in m.loop_triangles],int)+k); geo["UV"].append(np.array([[uv[l].uv[:] for l in t.loops] for t in m.loop_triangles],F4)); geo["pi"].append(np.full(len(m.loop_triangles),j)); k+=len(m.vertices)
np.savez(sal+f"{n}_geo.npz",**{a:np.concatenate(b) for a,b in geo.items()},nombres=np.array(nombres)); bpy.ops.wm.save_as_mainfile(filepath=sal+f"{n}_malla.blend",compress=True)
print("CONSTRUIDO",n,"tris",sum(len(f) for f in geo["F"]),"verts",k,"; ".join(LOG),f"total {time.time()-t0:.1f}")
