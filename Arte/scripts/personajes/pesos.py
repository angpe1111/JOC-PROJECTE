# Reparto de pesos de cada pieza entre los huesos, calculado con sus propias formas (en las medidas en que se esculpe)
from cabezas import *; import cuerpos as cu
def prepara(n):
    """deja listas las formas del personaje n para pesos()"""
    global C,FT,PIE
    C=cu.CUERPOS[n]
    FT=(cu.sudadera if C["tipo"]=="sudadera" else lambda f,m: cu.torso_camiseta(f,m,cuello=C.get("cuello",(.124,.120)),hem=C.get("hem",.585)))(C["torso"],C["manga"]).U; PIE=cu.Pie(**C["pie"])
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
