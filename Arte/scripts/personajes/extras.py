# Accesorios y pelo de cada personaje
from cabezas import *; import cuerpos as cu
def tubo(Q,r,n=8,cerrado=False,plano=None):
    """malla de un tubo a lo largo de la polilinea Q; plano=(vector, grosor) lo aplasta en esa direccion"""
    Q=np.asarray(Q,float); m=len(Q); r=np.broadcast_to(r,(m,)); T=np.gradient(Q,axis=0) if not cerrado else np.roll(Q,-1,0)-np.roll(Q,1,0); T/=np.linalg.norm(T,axis=1)[:,None]; up=np.array(plano[0] if plano else (0,0,1.),float); P=[];F=[]
    for i in range(m):
        a=np.cross(T[i],up); 
        if np.linalg.norm(a)<1e-3: a=np.cross(T[i],(1,0,0))
        a/=np.linalg.norm(a); b=np.cross(a,T[i])
        for j in range(n): t=2*np.pi*j/n; P.append(Q[i]+a*np.cos(t)*r[i]+b*np.sin(t)*r[i]*(plano[1] if plano else 1))
    for i in range(m if cerrado else m-1):
        for j in range(n): A,B=i*n+j,i*n+(j+1)%n; k=((i+1)%m)*n; F.append((A,B,k+(j+1)%n,k+j))
    if not cerrado: F.append(tuple(range(n))[::-1]); F.append(tuple((m-1)*n+j for j in range(n)))
    return np.array(P,F4),F
def suave(P,n,cerrado=False):
    P=np.asarray(P,float)
    if cerrado: P=np.concatenate([P[-3:],P,P[:3]]); t=np.arange(len(P))-3.; T=np.linspace(0,len(P)-6,n,endpoint=False)
    else: t=np.arange(len(P)).astype(float); T=np.linspace(0,len(P)-1,n)
    return np.stack([curva(t,P[:,i])(T) for i in range(3)],1)
def gafas(C,ob,refl):
    """montura rectangular redondeada azul, siguiendo la curva de la cara"""
    c=C.c_ojo; r=C.f["ojo"]["r"]; yl=c[1]-r-.020; x0=c[0]+.006; z0=c[2]-.006; a,b=.074,.057; E=[]
    for t in np.linspace(0,2*np.pi,41)[:-1]:
        k=3.4; u=np.sign(np.cos(t))*abs(np.cos(t))**(2/k); v=np.sign(np.sin(t))*abs(np.sin(t))**(2/k); w=a*(1+.05*v); x=x0+u*w; E.append((x,yl+.55*max(0,x-.05)**2*4,z0+v*b+(.004*u if v>0 else 0)))
    p,f=tubo(E,.0066,8,True,((0,1,0),1.25)); o=ob("gafas","Extras",p+cu.DZ,f); refl(o,"gafas.d")
    e0=min(E,key=lambda q:abs(q[0]-(x0-a))+abs(q[2]-(z0+b*.45))); pu=suave([(e0[0]+.002,e0[1],e0[2]),(.5*e0[0],e0[1]-.007,e0[2]+.010),(0,e0[1]-.010,e0[2]+.013),(-.5*e0[0],e0[1]-.007,e0[2]+.010),(-e0[0]-.002,e0[1],e0[2])],13); p,f=tubo(pu,.0066,8,False,((0,1,0),1.2)); ob("gafas.p","Extras",p+cu.DZ,f)
    e1=max(E,key=lambda q:q[0]+q[2]*.35); co,back,e2,w=C.m_oreja; o=C.f["oreja"]; fin=co-back*o["ancho"]*.62+e2*o["alto"]*.52                 # donde la oreja nace de la cabeza, por arriba
    ys=np.linspace(e1[1]+.030,fin[1]+.030,9); zs=np.interp(ys,[e1[1],fin[1]-.03,fin[1]+.030],[e1[2]-.004,fin[2]+.012,fin[2]+.004]); xs=np.linspace(.40,.05,500,dtype=F4); lat=[]
    for y,z in zip(ys,zs): PP=np.stack([xs,np.full(500,y,F4),np.full(500,z,F4)],1); lat.append(float(xs[np.argmax(C._base(PP)<0)]))
    pt=suave([(e1[0],e1[1],e1[2]-.004)]+[(max(x+.0075,e1[0]+.010 if i<2 else 0),y,z) for i,(x,y,z) in enumerate(zip(lat,ys,zs))],22); p,f=tubo(pt,.0068,8,False,((1,0,0),.55)); o=ob("gafas.t","Extras",p+cu.DZ,f); refl(o,"gafas.td")
def aro(C,ob,col="Extras",r=.0165,g=.0036,lado=1,nombre="aro"):
    co,back,e2,w=C.m_oreja; A,B=C.f["oreja"]["alto"],C.f["oreja"]["ancho"]; c=(co-e2*(A*.93)+w*.002)*V(lado,1,1)-V(0,0,r*.55); t=np.linspace(0,2*np.pi,21)[:-1]; e=(w*V(lado,1,1)); e=e/np.linalg.norm(e); p,f=tubo(np.stack([c+e*np.cos(x)*r*.92+V(0,0,1)*np.sin(x)*r for x in t]),g,8,True); ob(nombre,col,p+cu.DZ,f)
def auricular(C,ob,refl):
    """auriculares abiertos: pastilla delante de la oreja, gancho por encima, bateria detras y banda por la nuca"""
    import pelo; co,back,e2,w=C.m_oreja; A,B=C.f["oreja"]["alto"],C.f["oreja"]["ancho"]; L=lambda u,v,k: co+back*u*B+e2*v*A+w*k
    def piel(y,z): xs=np.linspace(.40,.05,500,dtype=F4); PP=np.stack([xs,np.full(500,y,F4),np.full(500,z,F4)],1); return float(xs[np.argmax(C._base(PP)<0)])
    a=L(-1.34,-.46,0); b=L(-1.16,.36,0); a[0]=piel(a[1],a[2])+.017; b[0]=piel(b[1],b[2])+.027
    t=np.linspace(0,1,9); p,f=tubo(a+(b-a)*t[:,None],np.array([.0085,.0180,.0220,.0235,.0232,.0215,.0180,.0135,.0085]),14,False,(V(1,0,0),.60)); o=ob("auricular","Extras",p+cu.DZ,f); refl(o,"auricular.d"); t=np.linspace(0,1,8)
    g=suave([b+(a-b)*.06,L(-1.00,.80,.022),L(-.66,1.12,.012),L(-.18,1.24,-.004),L(.34,1.04,-.020),L(.60,.52,-.034),L(.54,-.05,-.038)],24); p,f=tubo(g,np.linspace(.0076,.0072,24),8); o=ob("auricular.g","Extras",p+cu.DZ,f); refl(o,"auricular.gd")
    p1,p2=L(.54,.12,-.037),L(.44,-.52,-.036); p,f=tubo(p1+(p2-p1)*t[:,None],np.array([.0070,.0115,.0130,.0135,.0135,.0130,.0115,.0070]),12); o=ob("auricular.b","Extras",p+cu.DZ,f); refl(o,"auricular.bd")
    pe=pelo.Pelo(C); az=np.array([118,136,156,180.]); m=pe.esf(az,np.array([108,114,119,122.]),np.array([.034,.046,.054,.057])); iz=[p2]+list(m[:-1]); pt=suave(iz+[m[-1]]+[q*V(-1,1,1) for q in iz[::-1]],40); p,f=tubo(pt,.0056,8); ob("auricular.n","Extras",p+cu.DZ,f)
def reloj(ob):
    from caras_reloj import ejes; c0,u,o,v=ejes(); t=np.linspace(0,2*np.pi,31)[:-1]; p,f=tubo(np.stack([c0+(o*np.cos(x)*1.0+v*np.sin(x)*1.03)*.0475 for x in t]),.0050,10,True,(u,3.0)); ob("reloj","Extras",p,f)
    p,f=tubo(np.stack([c0+o*r for r in(.044,.0475,.0575,.0605,.0610)]),np.array([.0250,.0275,.0275,.0245,.0195]),20,False,(u,1.)); ob("reloj.e","Extras",p,f)
def raul(C,ob):
    """goma de la coleta, cordones de la capucha con sus ojales, y el pelo en dos piezas"""
    import pelo,pelo_raul as pr
    g=pr.GOMA; e=pr.EJE_/np.linalg.norm(pr.EJE_); a=V(1,0,0); b=np.cross(e,a); t=np.linspace(0,2*np.pi,29)[:-1]; p,f=tubo(np.stack([g+(a*np.cos(x)+b*np.sin(x))*.0485 for x in t]),.0125*(1+.10*np.sin(t*9)),10,True,(e,1.45)); ob("goma","Extras",p+cu.DZ,f)
    fs=[q[2] for q in cu.piezas("Raul") if q[0] in("torso","capucha")]
    def frente(x,z): y=np.linspace(-.42,-.10,1200,dtype=F4); P=np.stack([np.full(1200,x,F4),y,np.full(1200,z,F4)],1); d=np.minimum(fs[0](P),fs[1](P)); return float(y[np.argmax(d<0)])
    for sg,L,k in((1,.128,""),(-1,.108,".d")):
        x0,z0=.060,1.116; y0=frente(x0,z0); h=.006; nx=np.array([(frente(x0+h,z0)-frente(x0-h,z0))/(2*h),-1,(frente(x0,z0+h)-frente(x0,z0-h))/(2*h)]); nx/=np.linalg.norm(nx); c=np.array([x0,y0,z0]); u=np.cross(nx,(0,0,1.)); u/=np.linalg.norm(u); v=np.cross(u,nx)
        E=V(sg,1,1); p,f=tubo(np.stack([(c+nx*.0012+(u*np.cos(q)+v*np.sin(q))*.0118)*E for q in np.linspace(0,2*np.pi,19)[:-1]]),.0036,8,True); ob("ojal"+k,"Extras",p,f)
        zs=np.linspace(z0-.014,z0-L,13); xs=x0+.012*np.sin(np.linspace(0,1,13)*2.2)+(.004 if sg>0 else -.003)*np.linspace(0,1,13); ys=np.array([frente(x,z) for x,z in zip(xs,zs)])-.0085
        for i in range(1,13): ys[i]=min(ys[i],ys[i-1]+.004)
        for _ in range(3): ys[1:-1]=np.minimum(ys[1:-1],.25*ys[:-2]+.5*ys[1:-1]+.25*ys[2:])
        Q=[c-nx*.012,c+nx*.0075+np.array([0,0,.001]),c+nx*.0105+np.array([0,0,-.007])]+[np.array(q) for q in zip(xs,ys,zs)]; r=np.array([.0064]*30); r[-4:]=.0084; r[-1]=.0070; p,f=tubo(suave(np.array(Q)*np.array([sg,1,1]),30),r,8); ob("cordon"+k,"Sudadera",p,f)
    for k in("",".coleta"): p,f,u,a=pelo.HACE["Raul"+k](C).junta(); ob("coleta" if k else "pelo","Pelo",p+cu.DZ,f,uv=u,atr=a)
def pon(n,C,ob,refl):
    if n=="Raul": raul(C,ob)
    if n=="Clement":
        gafas(C,ob,refl); aro(C,ob)
        # cinta azul que cuelga del bolsillo izquierdo
        L=suave([(.128,-.262,.585),(.134,-.283,.598),(.142,-.293,.575),(.150,-.291,.50),(.157,-.286,.42),(.166,-.280,.365),(.180,-.274,.347),(.192,-.266,.366),(.194,-.262,.42),(.186,-.266,.50),(.176,-.270,.575),(.168,-.262,.60)],44); p,f=tubo(L,.0145,8,False,((.35,-1,0),.13)); ob("cinta","Extras",p,f)
    if n=="JoanRamon": auricular(C,ob,refl); aro(C,ob,r=.0175,g=.0042); reloj(ob)
    if n in("Albert","JoanRamon","Lisboa"):
        import pelo
        if n in pelo.HACE: p,f,u,a=pelo.HACE[n](C).junta(); ob("pelo","Pelo",p+cu.DZ,f,uv=u,atr=a)
