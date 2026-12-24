# Pelo de Raul: hacia atras, recogido en una goma en la nuca, y coleta ondulada. Medidas sacadas de la hoja del equipo
from pelo import *
GOMA=V(0,.205,.158); EJE_=V(0,.80,-.60); ARR=V(0,.60,.80)        # centro de la goma, hacia donde sale la coleta y "arriba" dentro del anillo
_f=tabla([0,9,18,26,35,44,60],[.322,.325,.3295,.333,.334,.329,.318]); _l=tabla([0,16,25,37,48,63,76,91,110],[.322,.319,.312,.304,.297,.284,.272,.270,.262]); _t=tabla([0,4,17,31,44,56,69,81,94,108,121,135,147,154],[.322,.321,.321,.323,.319,.312,.303,.294,.285,.277,.274,.262,.238,.224])
def vol(az,po):
    """radio (desde CP) de la superficie del pelo peinado"""
    a=np.abs((np.asarray(az,float)+180)%360-180); po=np.asarray(po,float); u=paso(a,0,90); v=paso(a,90,180); return np.where(a<90,_f(np.minimum(po,60))*(1-u)+_l(np.minimum(po,110))*u,_l(np.minimum(po,110))*(1-v)+_t(np.minimum(po,154))*v)
def dire(az,po): A=np.radians(az); B=np.radians(po); return np.stack([np.sin(B)*np.sin(A),-np.sin(B)*np.cos(A),np.cos(B)],-1)
def azpo(d): d=d/np.linalg.norm(d,axis=-1,keepdims=True); return np.degrees(np.arctan2(d[...,0],-d[...,1])),np.degrees(np.arccos(np.clip(d[...,2],-1,1)))
def sup(p,d,h=0.,borde=16.):
    """punto de la superficie del pelo en la direccion d; cerca del nacimiento baja hasta la piel"""
    d=np.asarray(d,float); f=d.shape[:-1]; d=np.atleast_2d(d); a,b=azpo(d); r=p.radio(a,b); g=np.maximum(vol(a,b)-r,.010); k=paso(dentro2(np.abs(a),b,BORDE["Raul"]),-1.,borde); return (CP+d/np.linalg.norm(d,axis=-1,keepdims=True)*(r+g*k+h)[...,None]).reshape(*f,3)
def casco(p):
    """volumen de debajo de los mechones, cerrado hasta la goma"""
    A=np.arange(0,360,7.5)-180.; Po=np.arange(0,151,5.); n=len(A); vs=[sup(p,dire(np.array(0.),np.array(.01)),-.009)]; at=[(0,0,1,-1,0,0)]; D=[9]
    for b in Po[1:]:
        d=dentro2(np.abs(A),np.full(n,b),BORDE["Raul"]); q=sup(p,dire(A,np.full(n,b)),-.0095); q=np.where((d>-1.)[:,None],q,CP+dire(A,np.full(n,b))*(p.radio(A,np.full(n,b))-.006)[:,None]); vs+=list(q); D+=list(d); g=gris(np.abs(A),np.full(n,b)); at+=[(b/140,a/180,1,-1,gg,0) for a,gg in zip(A,g)]
    F=[];U=[]; uv=lambda i,j:(Po[i]*.0045*np.cos(np.radians(A[0]+j*7.5)),Po[i]*.0045*np.sin(np.radians(A[0]+j*7.5)))
    for j in range(n): F.append((0,1+j,1+(j+1)%n)); U.append([uv(0,j),uv(1,j),uv(1,j+1)])
    for i in range(1,len(Po)-1):
        for j in range(n):
            q=(1+(i-1)*n+j,1+i*n+j,1+i*n+(j+1)%n,1+(i-1)*n+(j+1)%n)
            if max(D[v] for v in q)>-1: F.append(q); U.append([uv(i,j),uv(i+1,j),uv(i+1,j+1),uv(i,j+1)])
    vs=np.array(vs); f=F[n+3]; nn=np.cross(vs[f[1]]-vs[f[0]],vs[f[2]]-vs[f[0]])
    if float(nn@(vs[f[0]]-CP))<0: F=[f[::-1] for f in F]; U=[u[::-1] for u in U]
    us=sorted({v for f in F for v in f}); r={v:i for i,v in enumerate(us)}; p.M.append((vs[us].astype(F4),[tuple(r[v] for v in f) for f in F],U,np.array(at,F4)[us]))
def gris(a,b):
    """canas: franja clara de la sien hacia atras y patillas"""
    a=np.abs(np.asarray(a,float)); b=np.asarray(b,float); return np.clip(np.exp(-(((a-66)/20)**2+((b-74)/13)**2)**1.0)*1.25+.9*paso(b,84,94)*(1-paso(a,88,98)),0,1)
ANCHA=tabla([0,.05,.25,.55,.80,.93,1.0],[.90,.97,1,.92,.70,.50,.38]); GORDA=tabla([0,.04,.12,.40,.80,1.0],[.30,.62,.92,1,.85,.60]); nace=lambda po: float(np.interp(po,[41,46,52,60,68,78,88,107],[30,47,57,60,61,65,68,69]))
def peina(p,az,po,w,h=.004,arco=.0,g=None,gr=0.,luz=0.,m=11,n=8,t0=0.,t1=1.,raiz=1.,alza=0.,ola=0.,curvo=.24,forma=ANCHA):
    """mechon desde (az,po) hasta la goma, por la superficie. arco: cuanto se eleva la curva; t0,t1: trozo del recorrido"""
    a=dire(az,po); b=dire(180.,121.); 
    a=a.astype(float); b=b.astype(float); W_=np.arccos(np.clip(a@b,-1,1)); T=np.linspace(t0,t1,11); d=np.stack([(np.sin((1-t)*W_)*a+np.sin(t*W_)*b)/np.sin(W_) for t in T]); up=np.array([0,0,1.]); d=d+up*(arco*np.sin(np.pi*np.clip(T,0,1))**1.0)[:,None]
    lat=np.cross(d,b-a); lat/=np.maximum(np.linalg.norm(lat,axis=1),1e-6)[:,None]; d=d+lat*(ola*np.sin(T*np.pi*2.2+az))[:,None]; d/=np.linalg.norm(d,axis=1)[:,None]; P=sup(p,d,h,borde=15.)
    # al final entra en la goma, cada uno por su lado del anillo
    v=P[max(0,len(T)-4)]-GOMA; th=np.arctan2(float(v@ARR),float(v[0])); anillo=GOMA-EJE_*.012+(V(1,0,0)*np.cos(th)+ARR*np.sin(th))*.043; k=paso(T,.66,1.0)[:,None]; P=P*(1-k)+(P+(anillo-P))*k
    if t1>=.99: P=np.concatenate([P,[anillo+EJE_*.020]])
    if alza: P[0]=P[0]-dire(az,po)*.012*alza
    p.mechon(P,w,g or w*.42,gr,m=m,n=n,luz=luz,raiz=raiz,curvo=curvo,forma=forma,grueso=GORDA if forma is ANCHA else None)
# nacimiento del pelo de media cabeza (azimut, polar), de la frente a la nuca, y cuanto se eleva cada mechon camino de la goma
LINEA=np.array([(0,41.5),(9,41.2),(17,41.5),(26,41.8),(34,42.6),(41,44.2),(48,46.8),(54,50.0),(58.5,55),(60.5,61),(61.5,68),(63,75),(65.5,82),(70,87.5),(79,90.5),(89,92.5),(97,95),(102,101),(106,108),(112,116),(122,124),(135,129.5),(150,132.5),(165,134.5),(180,135)],float)
ARCO_=tabla([0,17,34,48,58,61,63,66,79,97,104,112,180],[.05,.075,.11,.135,.16,.185,.185,.165,.125,.06,.0,-.03,-.03])
FILAS=np.array([0,.004,.010,.018,.028,.042,.060,.085,.120,.165,.22,.28,.35,.42,.49,.56,.63,.70,.77,.84,.91,.96,1.])
def nacimiento(p,n=900):
    """linea de nacimiento de nuca a nuca pasando por la frente, a pasos iguales: distancia, azimut y polar (azimut seguido, de -180 a 180)"""
    u=np.linspace(0,len(LINEA)-1,n); az=np.interp(u,np.arange(len(LINEA)),LINEA[:,0]); po=np.interp(u,np.arange(len(LINEA)),LINEA[:,1]); az=np.concatenate([-az[:0:-1],az]); po=np.concatenate([po[:0:-1],po])
    for _ in range(40): az[1:-1]=.25*az[:-2]+.5*az[1:-1]+.25*az[2:]; po[1:-1]=.25*po[:-2]+.5*po[1:-1]+.25*po[2:]
    X=CP+dire(az,po)*np.asarray(p.radio(az,po))[:,None]; S=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(X,axis=0),axis=1))]); S-=S[len(S)//2]; return S,az,po
def cresta(x,x2,hondo): return np.clip(1-np.abs(x)**2.5,0,1)**.62-hondo*np.exp(-((x-x2)/.17)**2)
def peinado(p,n=6):
    """todo el pelo peinado en una sola superficie: mechones pegados unos a otros, con surcos, que nacen redondeados en la piel y acaban en la goma"""
    R=np.random.default_rng(23); S,AZ,PO=nacimiento(p); L=S[-1]; en=lambda s,Y: np.interp(s,S,Y)
    # anchos: los de delante, algo mayores; irregulares
    cor=[-L]
    while cor[-1]<L:
        a=abs(float(en(min(cor[-1]+.02,L),AZ))); w=float(np.interp(a,[0,30,56,62,70,100,125,180],[.0400,.0400,.0360,.0330,.0420,.0460,.0520,.0560])); cor.append(cor[-1]+w*(1+.30*R.uniform(-1,1)))
    cor=np.array(cor); cor=-L+(cor+L)*(2*L/(cor[-1]+L)); mu=np.array([0,0,1.]); fin=dire(180.,121.); x_=np.array([-1,-.80,-.42,0,.42,.80,1.]) if n==6 else np.linspace(-1,1,n+1)
    for k_ in range(len(cor)-1):
        q=R.uniform(-1,1,8); xs=x_.copy(); xs[1:-1]+=.06*R.uniform(-1,1,len(xs)-2); s=cor[k_]+(xs+1)/2*(cor[k_+1]-cor[k_]); az=en(s,AZ); po=en(s,PO); aa=np.abs(az); a=dire(az,po); W_=np.arccos(np.clip(a@fin,-1,1)); T=FILAS; m=len(T)
        d=np.stack([(np.sin((1-t)*W_)[:,None]*a+np.sin(t*W_)[:,None]*fin)/np.sin(W_)[:,None]+mu*(ARCO_(aa)*np.sin(np.pi*t))[:,None] for t in T]); d/=np.linalg.norm(d,axis=2,keepdims=True); A,B=azpo(d); r=np.asarray(p.radio(A,B)); g=np.maximum(vol(A,B)-r,.012)
        X=CP+d*(r+g)[...,None]; e=np.concatenate([np.zeros((1,len(s))),np.cumsum(np.linalg.norm(np.diff(X,axis=0),axis=2),axis=0)]); an=np.linalg.norm(X[:,-1]-X[:,0],axis=1); an0=max(an[4],1e-4); om=np.clip(an/an0,.18,1.)[:,None]
        # delante, los surcos bajan hasta la piel y dejan los picos del nacimiento; en la sien y la nuca, menos
        mu_=np.interp(aa,[0,45,60,75,180],[1.,.95,.62,.45,.40]); c=np.sqrt(1-(1-np.clip(e/.021,0,1))**2); T0=.0125; base=-.0080+(.0080+T0)*c+np.maximum(g-T0,0)*paso(e,.006,.090)+.0016*q[0]*paso(e,.01,.05)*(1-np.abs(xs)**4)
        hon=(.0060+.0020*q[1])*om+.0160*mu_*np.exp(-(e/.024)**1.3); alt=base-hon*(1-cresta(xs,.45*q[2],.20+.10*q[3])); P=CP+d*(r+alt)[...,None]
        # al final entra en la goma, cada uno por su lado del anillo
        v=P[-7]-GOMA; th=np.arctan2(v@ARR,v[:,0]); ani=GOMA-EJE_*.012+(V(1,0,0)*np.cos(th)[:,None]+ARR*np.sin(th)[:,None])*(.0430+.0022*(cresta(xs,.45*q[2],.2)-.5))[:,None]; k=paso(T,.66,1.)[:,None,None]; P=P*(1-k)+ani*k; P=np.concatenate([P,(ani+EJE_*.020)[None]]); m+=1
        el=np.concatenate([e[:,len(s)//2],[e[-1,len(s)//2]+.02]]); wd=np.linalg.norm(P[:,-1]-P[:,0],axis=1); T_=np.concatenate([T,[1.]]); nc=len(s); g0=np.interp(np.arange(len(s))*0+aa,[0,38,52,58,61,64,68,76,90,100,112,180],[.10,.14,.34,.74,.98,1.,.96,.80,.55,.25,.08,.05])*(1+.10*q[4])+.20*(q[5]>.45)*(aa<52); gr=np.clip(g0[None]*(1-.62*paso(T,.22,.80))[:,None],0,1); gr=np.concatenate([gr,gr[-1:]])
        at=np.stack([np.repeat(T_[:,None],nc,1),np.repeat(xs[None],m,0),np.ones((m,nc)),np.full((m,nc),k_+3.),gr,np.full((m,nc),.06*q[6])],-1).reshape(-1,6); F=[];U=[]; uv=lambda i,j:(xs[j]*.5*wd[i],el[i]); f=lambda i,j:i*nc+j
        for i in range(m-1):
            for j in range(nc-1): F.append((f(i,j),f(i,j+1),f(i+1,j+1),f(i+1,j))); U.append([uv(i,j),uv(i,j+1),uv(i+1,j+1),uv(i+1,j)])
        vs=P.reshape(-1,3); h=f(8,nc//2); nn=np.cross(vs[f(8,nc//2+1)]-vs[h],vs[f(9,nc//2)]-vs[h])
        if float(nn@(vs[h]-CP))<0: F=[z[::-1] for z in F]; U=[z[::-1] for z in U]
        p.M.append((vs.astype(F4),F,U,at.astype(F4)))
def patilla(p,sg,k0):
    """patilla corta de una pieza: sale de debajo de la franja de canas, se estrecha hacia abajo, se afina hasta la piel y acaba en puntas"""
    m,nc=16,21; t=np.linspace(0,1,m); x=np.linspace(-1,1,nc); X=x[None]*np.ones((m,1)); T=t[:,None]*np.ones((1,nc))
    dientes=np.abs(((x+1)*2.0+.15)%1-.5)*2                       # cuatro puntas
    fin=110.8-5.2*np.abs(x+.18)**2.2-2.6*(1-dientes); po=77+T*(fin-77)[None]
    med=74.0+.6*T; an=8.6-3.3*paso(T,.35,1.0); a_=sg*(med+X*an)
    bajo=1-paso(T,.55,1.0)**1.3; lado=1-paso(np.abs(X),.55,1.0)**1.6; surco=np.exp(-((((X+1)*2.0+.15)%1-.0)/.13)**2)+np.exp(-((((X+1)*2.0+.15)%1-1.)/.13)**2)
    H=-.0042+(.0042+.0088)*bajo*lado-.0019*surco*bajo*lado; P=p.esf(a_,po,H).reshape(-1,3)
    el=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(P.reshape(-1,nc,3)[:,nc//2],axis=0),axis=1))])
    at=np.stack([.04+.50*T,((X+1)*2.0+.15)%1*2-1,np.ones((m,nc)),k0+np.floor((X+1)*2.0+.15),np.full((m,nc),.72),-.02+.03*np.sin(7*X)],-1).reshape(-1,6); F=[];U=[]; g=lambda i,j:i*nc+j; uv=lambda i,j:(x[j]*.030,el[i])
    for i in range(m-1):
        for j in range(nc-1): F.append((g(i,j),g(i,j+1),g(i+1,j+1),g(i+1,j))); U.append([uv(i,j),uv(i,j+1),uv(i+1,j+1),uv(i+1,j)])
    h=g(4,nc//2); nn=np.cross(P[g(4,nc//2+1)]-P[h],P[g(5,nc//2)]-P[h])
    if float(nn@(P[h]-CP))<0: F=[z[::-1] for z in F]; U=[z[::-1] for z in U]
    p.M.append((P.astype(F4),F,U,at.astype(F4)))
def raul(C):
    p=Pelo(C); peinado(p); patilla(p,1,90); patilla(p,-1,95); return p
def coleta(C):
    """la coleta: mechones ondulados que salen de la goma, engordan y acaban en puntas vueltas hacia fuera"""
    p=Pelo(C); R=np.random.default_rng(11); p.rng=R
    cy=tabla([0,.05,.12,.22,.36,.50,.60],[.000,.052,.096,.120,.124,.118,.112]); cz=tabla([0,.05,.12,.22,.36,.50,.60],[0,-.030,-.082,-.175,-.312,-.452,-.545])      # eje de la coleta desde la goma (s = largo)
    an=tabla([0,.04,.10,.18,.30,.42,.52,.60],[.036,.070,.118,.160,.180,.158,.112,.064]); fo=tabla([0,.04,.10,.18,.30,.42,.52,.60],[.034,.052,.072,.086,.090,.078,.056,.032])      # semiancho y semifondo
    def lock(th,r,L,w,g,fase,amp,rizo,lado,gr=0.,luz=0.,m=17,n=10):
        s=np.linspace(0,1,10); S=s*L; ph=fase+S*2*np.pi/.205; A=amp*paso(S,.05,.17); x=np.cos(th)*r*an(S)+A*np.cos(ph)*(.9 if abs(np.sin(th))>.4 else .5)+rizo*lado*paso(s,.80,1.)**1.5; y=np.sin(th)*r*fo(S)+A*np.sin(ph)*.55*(1 if np.sin(th)>-.2 else .3)+max(0,np.sin(th)*.6+.25)*rizo*.8*paso(s,.82,1.)
        q=np.stack([x,GOMA[1]+cy(S)+y,GOMA[2]+cz(S)+.016*np.sin(ph*.5)*(S>.1)+rizo*.55*paso(s,.86,1.)**2],1); k=paso(S,.0,.05)[:,None]; ini=GOMA+EJE_*(.006+S)[:,None]+(V(1,0,0)*np.cos(th)+ARR*np.sin(th))*.040*r; q=ini*(1-k)+q*k
        o=np.array([np.cos(th),np.sin(th)*1.2,.12]); p.mechon(q,w,g,gr,n=n,m=m,luz=luz,raiz=1.1,N=o/np.linalg.norm(o),curvo=.10,surcos=3.2)
    # relleno por dentro y capa de fuera (th: 90 atras, 0 su izquierda, -90 pegado a la espalda)
    for th,L in((-90,.50),(-45,.50),(-135,.49),(0,.44),(180,.45)): j=R.uniform(-1,1,4); lock(np.radians(th+8*j[0]),.42,L,.046,.030,j[1]*3,.010,.012,np.sign(np.cos(np.radians(th))) or 1,luz=-.10)
    k=0
    for th,L,w,rz in((90,.575,.046,.030),(66,.545,.044,.040),(114,.550,.044,.040),(42,.560,.044,.046),(138,.525,.044,.046),(18,.480,.042,.052),(162,.505,.042,.052),(-8,.420,.039,.056),(188,.400,.039,.056),(-34,.460,.039,.040),(214,.450,.039,.040),(-62,.42,.038,.016),(242,.42,.038,.016)):
        j=R.uniform(-1,1,5); lock(np.radians(th+4*j[0]),.86,L*(1+.03*j[1]),w*(1+.08*j[2]),.0215,k*1.9+j[3],.0210,rz,np.sign(np.cos(np.radians(th))) if abs(np.cos(np.radians(th)))>.05 else (1 if k%2 else -1),luz=.05*j[4],gr=(.18 if j[2]>.3 else 0,0)); k+=1
    for th,L,w in((78,.50,.017),(102,.47,.017),(54,.43,.016),(128,.45,.016),(30,.37,.016),(152,.38,.016),(5,.31,.015),(176,.30,.015)):      # mechones finos por encima
        j=R.uniform(-1,1,5); lock(np.radians(th+5*j[0]),1.02,L*(1+.06*j[1]),w,.0085,k*2.3+j[3],.0200,.030,np.sign(np.cos(np.radians(th))) or 1,luz=.12+.05*j[4],gr=.30 if j[2]>0 else 0,m=15,n=8); k+=1
    return p
PALETA["Raul"]=((44,34,29),(104,83,70),(170,144,124),(104,102,103),(214,213,212)); PALETA["Raul.coleta"]=((42,29,22),(108,78,60),(178,142,116),(104,100,98),(206,202,198))
HACE["Raul"]=raul; HACE["Raul.coleta"]=coleta
