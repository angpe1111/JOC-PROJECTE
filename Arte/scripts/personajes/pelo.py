# Pelo a mechones grandes: cada mechon es un barrido con forma de hoja sobre el cuero cabelludo
from cabezas import *
FORMA=tabla([0,.12,.32,.55,.75,.88,.96,1.0],[.42,.78,1,.92,.66,.38,.16,.0]); GRUESO=tabla([0,.15,.40,.65,.85,.96,1.0],[.35,.80,1,.88,.58,.26,.04])
class Pelo:
    def __init__(s,C,nombre=None):
        s.C=C; az=np.arange(-180,181,5.); po=np.arange(0,151,3.); A,B=np.meshgrid(np.radians(az),np.radians(po),indexing='ij'); d=np.stack([np.sin(B)*np.sin(A),-np.sin(B)*np.cos(A),np.cos(B)],-1).reshape(-1,3).astype(F4); r=np.full(len(d),.2,F4)
        for _ in range(40): r=r-np.clip(C._base(CP+d*r[:,None]),-.03,.03)*.9
        s.R=r.reshape(len(az),len(po)); s.D=None; s.M=[]; s.rng=np.random.default_rng(5)
        if nombre: import dibujo; s.D=dibujo.Dibujo(nombre,C); x=s.D.x; s.Rc=rot(ey=x[2])@rot(ex=x[1])@rot(ez=-x[0])
    # ---- de donde salen los puntos
    def radio(s,az,po):
        a=np.clip((np.asarray(az,float)+180)%360/5,0,71.999); b=np.clip(np.asarray(po,float)/3,0,49.999); i=a.astype(int); j=b.astype(int); fa=a-i; fb=b-j; R=s.R; return R[i,j]*(1-fa)*(1-fb)+R[i+1,j]*fa*(1-fb)+R[i,j+1]*(1-fa)*fb+R[i+1,j+1]*fa*fb
    def esf(s,az,po,h):
        """punto sobre el cuero: azimut (0 delante, + lado x>0), polar (0 coronilla) y altura"""
        A=np.radians(az); B=np.radians(po); d=np.stack([np.sin(B)*np.sin(A),-np.sin(B)*np.cos(A),np.cos(B)],-1); return CP+d*(s.radio(az,po)+h)[...,None]
    def fuera(s,x,y):
        """0 en la coronilla, 1 donde el craneo ya cae en vertical (visto desde arriba)"""
        x=x*float(s.C.ca(.44))/.215; r=np.hypot(x,y+.03); az=np.degrees(np.arctan2(x,-(y+.03))); po=np.linspace(0,88,60); return r/float((s.radio(np.full(60,az),po)*np.sin(np.radians(po))).max())
    def alto(s,x,y,h):
        """punto visto desde arriba (x,y)"""
        x=x*float(s.C.ca(.44))/.215; w=np.array([x,y+.03,.0]); r=np.hypot(w[0],w[1]); az=np.degrees(np.arctan2(w[0],-w[1])); po=np.linspace(0,88,200); R=s.radio(np.full(200,az),po)*np.sin(np.radians(po)); i=int(np.argmin(np.abs(R-r))); return s.esf(np.array(az),np.array(po[i]),np.array(h))
    def dib(s,px,py,h):
        """punto del boceto: donde el rayo toca el cuero levantado h; si no lo toca, el punto mas cercano (silueta)"""
        x=s.D.x; t=np.array([px,py],F4); q=t.copy()
        for _ in range(5):
            d=np.zeros(2,F4)
            for i in range(len(s.D.Q)): d=d+s.D.fi(norma((q-s.D.Q[i])[None]))[0]*s.D.w[i]
            q=t-d
        n=700; y=np.linspace(-.60,.35,n,dtype=F4); L=np.stack([np.full(n,(q[0]-x[4])/x[3],F4),y,np.full(n,(x[5]-q[1])/x[3],F4)],1)@s.Rc; e=s.C._base(L.astype(F4))-h; k=int(np.argmax(e<0)) if (e<0).any() else int(np.argmin(e)); return L[k]
    # ---- mechon
    def mechon(s,Q,w,g,gris=0,n=10,m=10,curvo=.24,surcos=2.5,luz=0,raiz=1,N=None,forma=None,grueso=None):
        """Q: puntos de raiz a punta; w,g: semiancho y semigrosor maximos (m)"""
        Q=np.asarray(Q,float); L=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(Q,axis=0),axis=1))]); L/=L[-1]; c=[curva(L,Q[:,i]) for i in range(3)]; t=1-(1-np.linspace(0,1,m+1))**1.25; e=1e-3
        P=np.stack([f(t) for f in c],1).astype(float); T=np.stack([f(np.minimum(t+e,1))-f(np.maximum(t-e,0)) for f in c],1); T/=np.maximum(np.linalg.norm(T,axis=1),1e-9)[:,None]
        if N is None: N=grad(s.C._base,P.astype(F4),.004)
        else: N=np.broadcast_to(np.asarray(N,float),P.shape).copy()
        N=N-(N*T).sum(1)[:,None]*T; N/=np.maximum(np.linalg.norm(N,axis=1),1e-9)[:,None]
        for _ in range(3): N[1:-1]=.25*N[:-2]+.5*N[1:-1]+.25*N[2:]; N=N-(N*T).sum(1)[:,None]*T; N/=np.maximum(np.linalg.norm(N,axis=1),1e-9)[:,None]
        B=np.cross(T,N); W=(forma or FORMA)(t)*w; G=(grueso or GRUESO)(t)*g; W[0]*=raiz; k=len(s.M); vs=[];at=[]; g0,g1=gris if isinstance(gris,tuple) else (gris,gris); gt=g0+(g1-g0)*paso(t,.25,.95)
        for i in range(m):
            for j in range(n):
                a=2*np.pi*j/n; x=np.cos(a); y=np.sign(np.sin(a)+1e-9)*max(0,1-abs(x)**2.6)**(1/2.6); al=(y if y>0 else .55*y)*G[i]*(1+(.10*np.cos(x*np.pi*surcos+k) if y>0 else 0)); ca=(x*W[i])**2/(2*curvo); vs.append(P[i]+B[i]*x*W[i]+N[i]*(al-ca)); at.append((t[i],x,y,k,gt[i],luz))
        vs.append(P[m]); at.append((1,0,.3,k,g1,luz)); F=[];U=[]; lo=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))])
        def largo(i,sg):                                   # desarrollo real de la seccion: ni estira ni aprieta la pintura
            x=np.cos(np.pi*np.arange(n//2+1)/(n//2)); y=np.array([max(0,1-abs(c)**2.6)**(1/2.6) for c in x]); q=np.stack([x*W[i],y*G[i]*(1 if sg>0 else .55)],1); l=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]); return l[-1]/2-l
        SU=[largo(i,1) for i in range(m)]; SB=[largo(i,-1) for i in range(m)]
        def uv(i,j,ar): i=min(i,m-1) if i<m else m; k_=j if ar else n-j; return ((SU if ar else SB)[i][k_]*(1 if ar else .45)+(0 if ar else 3.4*w),lo[i]*(1 if ar else .45))
        for i in range(m-1):
            for j in range(n): ar=j<n/2; F.append((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j)); U.append([uv(i,j,ar),uv(i,j+1,ar),uv(i+1,j+1,ar),uv(i+1,j,ar)])
        for j in range(n): ar=j<n/2; F.append(((m-1)*n+j,(m-1)*n+(j+1)%n,m*n)); U.append([uv(m-1,j,ar),uv(m-1,j+1,ar),((0 if ar else 3.4*w),lo[m]*(1 if ar else .45))])
        vs=np.array(vs); a,b=vs[F[2][0]],vs[F[2][1]]; c_=vs[F[2][3]]; nn=np.cross(b-a,c_-a)
        if float(nn@(vs[F[2][0]]+vs[F[2][1]]-2*P[0]))<0: F=[f[::-1] for f in F]; U=[u[::-1] for u in U]
        s.M.append((vs.astype(F4),F,U,np.array(at,F4)))
    def fila(s,azs,p0,p1,w,h=(.004,.018,.020,.017),barre=0,gris=0,var=(2.5,3,4,.14),m=7,n=6,luz=.09,g=None,punta=.30):
        """mechones en fila: bajan de polar p0 a p1; barre: lo que se desvian en azimut"""
        for a in azs:
            q=s.rng.uniform(-1,1,6); a0=p0(a) if callable(p0) else p0; a1=p1(a) if callable(p1) else p1; a0+=q[0]*var[1]; a1+=q[1]*var[2]; b=(barre(a) if callable(barre) else barre)*(1+.45*q[2]); t=np.array([0,.33,.68,1]); az=a+q[3]*var[0]+b*np.array([-.35,0,.45,1.05]); H=np.array(h)*(1+np.array([0,.10,.15,punta])*q[4]); W=w*(1+var[3]*q[5])
            s.mechon(s.esf(az,a0+(a1-a0)*t,H),W,g or min(.014,W*.44),gris(a) if callable(gris) else gris,m=m,n=n,luz=luz*q[0])
    def remolino(s,c,radios,largo,w,h,gris=0,ang=(-115,115),paso_=.050,m=7,n=6,giro=0,g=None,luz=.09):
        """pelo de arriba visto desde el techo: sale del remolino c hacia delante y hacia los lados"""
        for r in radios:
            k=max(3,int(np.radians(ang[1]-ang[0])*r/paso_)+1); 
            for a in np.linspace(ang[0],ang[1],k):
                q=s.rng.uniform(-1,1,6); a_=np.radians(a+q[0]*7); d=np.array([np.sin(a_),-np.cos(a_)]); e=np.array([d[1],-d[0]]); L_=largo*(1+.22*q[1]); o=np.array(c)+d*r+e*q[2]*.008; gi=giro+.022*q[3]; f_=o+d*L_
                if s.fuera(*f_)>.93: continue
                P=[s.alto(*(o+d*L_*t+e*gi*t*t),z*(1+.16*q[4]*(t>.5))) for t,z in zip((-.15,.30,.70,1.),h)]; s.mechon(P,w*(1+.16*q[5]),g or w*.46,gris(a,r) if callable(gris) else gris,m=m,n=n,luz=luz*q[1])
    def casco(s,borde,h,gris=lambda a,b:0*a,da=8,dp=5,suave=11):
        """gorro de pelo que tapa el craneo bajo los mechones; muere en el borde"""
        A=np.arange(0,360,da)-180.; Po=np.arange(0,146,dp).astype(float); vs=[s.esf(np.array(0.),np.array(0.),np.array(h))]; at=[(0,0,1,-1,0,0)]; k=-1
        for p in Po[1:]:
            d=dentro2(np.abs(A),np.full(len(A),p),borde); H=np.where(d>0,.002+(h-.002)*paso(d,0,suave),-.004-.0012*np.minimum(-d,12)); P=s.esf(A,np.full(len(A),p),H); g=gris(np.abs(A),np.full(len(A),p)); vs+=list(P); at+=[(p/140,a/180,1,-1,gg,0) for a,gg in zip(A,g)]
        n=len(A); F=[];U=[]; D=np.concatenate([[9],np.concatenate([dentro2(np.abs(A),np.full(n,p),borde) for p in Po[1:]])]); uv=lambda i,j:(Po[i]*.0045*np.cos(np.radians(A[0]+j*da)),Po[i]*.0045*np.sin(np.radians(A[0]+j*da)))
        for j in range(n): F.append((0,1+j,1+(j+1)%n)); U.append([uv(0,j),uv(1,j),uv(1,j+1)])
        for i in range(1,len(Po)-1):
            for j in range(n):
                q=(1+(i-1)*n+j,1+i*n+j,1+i*n+(j+1)%n,1+(i-1)*n+(j+1)%n)
                if max(D[v] for v in q)>-1: F.append(q); U.append([uv(i,j),uv(i+1,j),uv(i+1,j+1),uv(i,j+1)])
        vs=np.array(vs); f=F[n+3]; nn=np.cross(vs[f[1]]-vs[f[0]],vs[f[2]]-vs[f[0]])
        if float(nn@(vs[f[0]]-CP))<0: F=[f[::-1] for f in F]; U=[u[::-1] for u in U]
        usados=sorted({v for f in F for v in f}); r={v:i for i,v in enumerate(usados)}; s.M.append((vs[usados].astype(F4),[tuple(r[v] for v in f) for f in F],U,np.array(at,F4)[usados]))
    def junta(s):
        V_=[];F=[];U=[];A=[];k=0
        for v,f,u,a in s.M: V_.append(v); F+=[tuple(i+k for i in q) for q in f]; U+=u; A.append(a); k+=len(v)
        return np.concatenate(V_),F,U,np.concatenate(A)
def color(A,N,P,pal,ruidos=1.,fino=1.,raiz=(.22,.50),borde=.42):
    """color de cada punto del pelo a partir de sus atributos (t, lateral, cara, id, gris, luz)"""
    t,x,y,k,gr,luz=A.T; k=np.round(k); osc,med,cla,ga,gb=[np.array(c,F4)/255 for c in pal]; h=lambda n: (np.sin(k*12.9898+n*78.233)*43758.5453)%1
    q=np.stack([x*3.2+k*7.3,t*1.6+k*3.1,np.zeros_like(x)],1).astype(F4); f=ruido(q*V(1.6*fino,1,1),2.2)*.55+ruido(q*V(3.6*fino,1.2,1),2.2,3)*.35+ruido(q*V(8*fino,1.6,1),2.2,5)*.25*fino; fg=ruido(q*V(1.3*fino,.8,1),2.2,9)*.6+ruido(q*V(3.0*fino,.9,1),2.2,11)*.5*fino; f=np.where(k<0,ruido(np.stack([x*30,t*3,0*x],1).astype(F4),1.5)*.6,f)*ruidos
    br=np.exp(-((t-.40-.10*h(1))/.20)**2)*np.clip(1-np.abs(x)**2.2,0,1)*(.75+.5*h(2))+luz; w=np.clip(.30+.42*f+.55*br*(k>=0),0,1)
    c=np.where((w<.5)[:,None],osc+(med-osc)*(w*2)[:,None],med+(cla-med)*(w*2-1)[:,None])
    c=c*(1-raiz[1]*(1-paso(t,.0,raiz[0]))*(k>=0))[:,None]*(1-borde*paso(np.abs(x),.72,1.0)*(k>=0))[:,None]*(1-.55*(y<-.05)*(k>=0))[:,None]
    g=paso(gr*1.55+.75*(f if fino==1 else fg)-.35+.10*(t-.5),.05,.75)*np.clip(gr*4,0,1); cg=ga+(gb-ga)*np.clip(.5+.75*f+.35*br,0,1)[:,None]; cg=cg*(1-.35*paso(np.abs(x),.75,1.0))[:,None]*(1-.35*(1-paso(t,0,.2)))[:,None]; return np.clip(c*(1-g[:,None])+cg*g[:,None],0,1)
PALETA={"Albert":((36,29,26),(88,73,64),(152,132,116),(74,70,69),(176,173,168)),"JoanRamon":((18,15,15),(46,39,36),(98,86,78),(86,84,84),(196,194,190)),"Lisboa":((26,20,17),(66,50,41),(122,98,80),(80,72,66),(130,120,110))}
# ------------------------------------------------------------------------------------------------ peinados
def albert(C):
    p=Pelo(C,"Albert"); e=2.959; u=.00151/e
    def L(pts,w,g=None,gris=0,**k): p.mechon([p.dib(480+x/e,60+y/e,h-(.022 if i==0 else 0)) for i,(x,y,h) in enumerate(pts)],w*u*.5*1.12,g or min(.024,w*u*.36),gris,**k)
    p.casco(BORDE["Albert"],.022,gris=lambda a,b: .55*paso(b,72,92)*paso(a,30,50)*(1-paso(a,120,150)))
    # detras y lados (primero lo de abajo)
    R=p.rng
    def fila(azs,p0,p1,w,h0=.014,h1=.034,barre=14,gris=0,largo=1.):
        for a in azs:
            j=R.uniform(-1,1,6); q0=p0+j[0]*3; q1=p1+j[1]*4; b=barre*(1+.4*j[2]); t=np.array([0,.33,.68,1]); az=a+j[3]*3+b*np.array([-.35,.0,.45,1.05]); po=q0+(q1-q0)*t; h=np.array([h0,h1*1.0,h1*1.02,h1*(1.10+.25*j[4])]); p.mechon(p.esf(az,po,h),w*(1+.12*j[5]),min(.015,w*.36),gris if not callable(gris) else gris(a),m=13,luz=.10*j[0])
    fila(np.arange(112,252,20),94,139,.034,.006,.019,14); fila(np.arange(100,266,23),66,119,.045,.008,.025,18); fila(np.arange(88,276,27),36,95,.054,.012,.031,22); fila(np.arange(70,292,37),8,67,.060,.014,.036,26)
    g=lambda a: .55
    for sg in(1,-1):
        for a,p0,p1,w,gr in((78,70,101,.030,.45),(98,66,103,.032,.35),(66,58,92,.030,.40),(88,50,86,.036,.2),(108,44,84,.036,.05),(70,38,74,.036,.05)):
            j=R.uniform(-1,1,4); b=-10*sg*(1 if sg<0 else -1)*.6; az=np.array([a-4,a,a+4,a+9])*sg; po=np.linspace(p0,p1,4)+j[0]*2; p.mechon(p.esf(az,po,np.array([.010,.027,.030,.027+.006*j[1]])),w,min(.014,w*.40),gr)
    # sienes: tapan el gorro entre el flequillo y la oreja
    for sg in(1,-1):
        for a,b,p0,p1,w,gr in((34,58,44,88,.036,.12),(50,74,40,92,.038,.15),(66,84,46,98,.036,.20),(52,60,66,101,.026,.42),(62,72,74,107,.024,.36),(44,52,52,82,.028,.30),(58,64,90,112,.019,.30),(66,72,90,116,.020,.34),(75,80,88,116,.020,.30),(82,86,86,112,.018,.25)):
            j=R.uniform(-1,1,5); az=np.array([a,a+(b-a)*.35,a+(b-a)*.72,b+3*j[0]])*sg; po=np.array([p0,p0+(p1-p0)*.36,p0+(p1-p0)*.70,p1+3*j[1]]); p.mechon(p.esf(az,po,np.array([.006,.019,.021,.017+.006*j[2]])),w,min(.013,w*.38),gr,luz=.06*j[3])
    # arriba, de la coronilla hacia el flequillo
    for q,w in(([(.02,.13),(.04,.03),(.00,-.07),(-.06,-.145)],.042),([(.09,.10),(.11,.0),(.075,-.085),(.02,-.155)],.040),([(-.06,.12),(-.06,.03),(-.09,-.06),(-.14,-.12)],.042),([(-.12,.08),(-.135,.0),(-.16,-.07),(-.185,-.11)],.038),([(.14,.07),(.155,-.02),(.145,-.09),(.12,-.15)],.038)):
        p.mechon([p.alto(x,y,h) for (x,y),h in zip(q,(.020,.036,.038,.034))],w,.022)
    # lo que se ve en el boceto
    L([(330,650,.012),(338,720,.012),(335,790,.010)],42,.010,.25); L([(405,600,.010),(375,665,.012),(355,745,.012),(345,850,.008)],66,.011,.45)
    L([(290,510,.022),(255,585,.026),(240,650,.026),(243,712,.020)],66,.016,.45); L([(475,395,.014),(385,440,.022),(312,492,.026),(258,565,.028)],96,.018,.05); L([(440,430,.014),(365,482,.020),(300,550,.024),(255,632,.026)],86,.017,.35)
    L([(415,560,.010),(372,612,.016),(330,655,.018),(296,700,.018)],62,.012,.55); L([(428,488,.012),(396,538,.018),(345,588,.024),(272,642,.026)],72,.014,.72)
    L([(305,410,.026),(256,478,.030),(226,550,.030),(214,630,.030)],70,.016,.1); L([(335,315,.028),(272,372,.034),(230,440,.034),(204,517,.034)],80,.017)
    L([(1000,435,.022),(1050,475,.028),(1078,518,.030),(1089,562,.030)],64,.016,.1); L([(955,395,.022),(1010,425,.030),(1047,468,.032),(1064,518,.030)],74,.017)
    L([(540,205,.030),(465,208,.036),(395,248,.036),(330,284,.036),(271,284,.036)],78,.019); L([(720,175,.030),(625,152,.034),(545,166,.036),(485,166,.036),(439,141,.036)],64,.017)
    L([(905,265,.026),(862,195,.034),(797,146,.036),(737,128,.036),(681,104,.036)],70,.018)
    L([(660,205,.034),(545,232,.044),(462,292,.044),(402,348,.040),(345,379,.036),(299,372,.036)],128,.026)
    L([(740,262,.032),(645,298,.042),(572,340,.040),(516,396,.034),(486,466,.026)],112,.024)
    L([(905,335,.022),(850,338,.026),(805,352,.024),(764,364,.020)],56,.014)
    L([(900,305,.026),(815,298,.038),(742,325,.038),(685,371,.034),(649,434,.026)],98,.022)
    L([(925,345,.028),(893,262,.044),(822,214,.050),(742,212,.050),(662,226,.048),(604,214,.046),(562,179,.046)],112,.027)
    L([(925,370,.020),(930,335,.026),(985,352,.036),(1046,378,.040),(1101,441,.038)],86,.020); L([(935,372,.020),(976,326,.032),(1016,301,.040),(1063,307,.044)],34,.010); L([(935,365,.022),(976,297,.036),(988,240,.042),(971,188,.044)],44,.012)
    L([(918,375,.022),(948,312,.038),(944,245,.046),(916,186,.048),(874,139,.050)],82,.021)
    return p
def joanramon(C):
    """corto y despuntado: de la coronilla hacia delante, flequillo a picos con puntas canosas y lados grises"""
    p=Pelo(C); A=np.arange; lados=lambda f: [f(A(*k)) for k in ()]
    p.casco(BORDE["JoanRamon"],.013,gris=lambda a,b: .85*paso(b,58,84)*paso(a,40,56)*(1-paso(a,104,140)),suave=9)
    p.fila(A(112,250,11.5),104,132,.0200,(.002,.012,.013,.010),barre=0,gris=.22,var=(3,3,4,.15)); p.fila(A(106,256,12.5),84,113,.0225,(.003,.015,.017,.014),barre=3,gris=.12); p.fila(A(98,264,13.5),64,95,.0245,(.004,.018,.020,.018),barre=4,gris=.06); p.fila(A(96,268,16),44,76,.0265,(.005,.021,.024,.022),barre=6); p.fila(A(94,272,21),25,57,.0290,(.006,.024,.028,.027),barre=8); p.fila(A(72,290,24),9,41,.0290,(.008,.025,.030,.031),barre=10)
    for sg in(1,-1):
        q=lambda *k: sg*A(*k); b=-sg*4
        p.fila(q(55,100,7.2),lambda a: 82 if abs(a)>66 else 78,lambda a: float(np.interp(abs(a),[52,62,72,84,100],[96,104,106,99,104])),.0150,(.001,.010,.011,.008),barre=b,gris=.95,var=(2,3,2.5,.14))
        p.fila(q(50,112,8.0),66,lambda a: float(np.interp(abs(a),[50,60,75,112],[88,93,94,96])),.0180,(.002,.013,.015,.012),barre=b,gris=lambda a: float(np.interp(abs(a),[50,85,112],[.95,.75,.30])))
        p.fila(q(46,112,9.0),50,lambda a: float(np.interp(abs(a),[46,60,112],[75,80,82])),.0205,(.003,.016,.019,.016),barre=b*1.4,gris=lambda a: float(np.interp(abs(a),[46,75,112],[.70,.42,.10])))
        p.fila(q(42,112,11.),35,66,.0235,(.004,.020,.024,.022),barre=b*1.6,gris=(.05,.35))
    p.remolino((0,.085),(.020,.056,.092,.128,.164,.196),.094,.0255,(.004,.025,.031,.035),gris=lambda a,r:(0,.12+.25*(r>.12)))
    p.remolino((0,.085),(.205,.240),.078,.0225,(.006,.024,.029,.030),gris=(0,.45),ang=(-62,62),paso_=.034)
    # flequillo a picos
    for a,l,w,g in((-43,61,.018,.9),(-36,58,.020,.75),(-30,62,.019,.85),(-23,57,.021,.7),(-17,63,.020,.85),(-10,58.5,.021,.75),(-4,65,.022,.9),(3,60,.020,.8),(9,64,.021,.9),(16,57.5,.021,.7),(23,61.5,.020,.85),(29,57,.020,.7),(36,60.5,.019,.85),(43,62,.018,.9)):
        j=p.rng.uniform(-1,1,3); t=np.array([0,.35,.7,1]); p.mechon(p.esf(a*.86+np.array([0,.05,.10,.14])*a+t*t*5*j[0],33+(l-33)*t,np.array([.012,.024,.021,.012+.004*j[1]])),w*1.05,w*.44,(.05,g),n=8,m=9,luz=.06*j[2])
    return p
def lisboa(C):
    """castano oscuro, corto y revuelto: mechones que salen en punta en las sienes y remolino arriba"""
    p=Pelo(C); A=np.arange
    p.casco(BORDE["Lisboa"],.015,suave=9)
    p.fila(A(110,254,13),104,136,.0245,(.002,.014,.016,.016),barre=3,var=(3,3,5,.15)); p.fila(A(102,262,14.5),82,117,.0285,(.004,.018,.022,.022),barre=6); p.fila(A(96,268,16.5),60,97,.0315,(.005,.022,.027,.027),barre=8); p.fila(A(92,272,20),38,75,.0345,(.006,.026,.032,.032),barre=10); p.fila(A(88,280,26),18,52,.0370,(.007,.029,.036,.037),barre=12); p.fila(A(66,300,29),6,38,.0360,(.010,.030,.037,.040),barre=14)
    for sg in(1,-1):
        q=lambda *k: sg*A(*k); b=sg*5
        p.fila(q(57,98,8.5),lambda a: 82,lambda a: float(np.interp(abs(a),[52,62,72,84,100],[97,106,107,98,102])),.0170,(.001,.011,.013,.011),barre=-b*.5,var=(2,3,3,.14))
        p.fila(q(53,112,9.5),62,lambda a: float(np.interp(abs(a),[50,60,80,112],[84,92,96,98])),.0225,(.002,.016,.024,.031),barre=b*.8,punta=.45)
        p.fila(q(47,112,11.),46,lambda a: float(np.interp(abs(a),[45,60,112],[69,80,84])),.0255,(.004,.021,.030,.038),barre=b*1.2,punta=.45)
        p.fila(q(42,112,13.),30,62,.0285,(.005,.025,.032,.034),barre=b*1.6)
    p.remolino((.012,.070),(.020,.062,.104,.146,.186),.104,.0305,(.005,.028,.035,.041),paso_=.054,giro=.012); p.remolino((.012,.070),(.215,.245),.074,.0255,(.006,.026,.031,.034),ang=(-60,60),paso_=.042,giro=.010)
    # nace en la frente y sube de punta, algo echado a su derecha; debajo, puntitas cortas que rompen la linea
    for a in np.arange(-46,47,6.6):
        j=p.rng.uniform(-1,1,5); t=np.array([0,.30,.66,1]); l0=float(np.interp(abs(a),[0,14,28,40,47],[51.5,51.5,53.5,58,64])); L_=20+5*j[0]; p.mechon(p.esf(a+(-9+7*j[1])*t*t,l0+.6+1.9*j[4]-L_*t**1.15,np.array([-.013,.017,.036,.050+.012*j[2]])),.0215*(1+.15*j[3]),.0105,0,n=8,m=9,luz=.06*j[4],raiz=.45)
    for a,l,w in((-37,8.5,.0150),(-31,4.5,.0120),(-19,5.5,.0135),(-12.5,3.0,.0115),(3,4.0,.0120),(17,5.8,.0135),(24,3.2,.0110),(35,7.5,.0150),(41,4.5,.0125)):      # pelillos que caen y rompen la linea
        j=p.rng.uniform(-1,1,4); l0=float(np.interp(abs(a),[0,14,28,40,47],[51.5,51.5,53.5,58,64])); p.mechon(p.esf(a+np.array([0,1,3,6])*(1 if a>0 else -1)*(.8+.5*j[0]),l0-7+(7+l)*np.array([0,.35,.72,1]),np.array([.010,.020,.017,.013+.005*j[1]])),w,w*.48,0,n=8,m=8,luz=.05*j[2])
    for a in np.arange(-41,43,9.4):
        j=p.rng.uniform(-1,1,5); t=np.array([0,.35,.7,1]); l0=float(np.interp(abs(a),[0,14,28,40,47],[51.5,51.5,53.5,58,64])); p.mechon(p.esf(a+(5*j[1]+.10*a)*t,l0-15+(16.5+2.5*j[0])*t,np.array([.012,.030,.032,.026+.007*j[2]])),.0165*(1+.15*j[3]),.0085,0,n=8,m=8,luz=.06*j[4])
    # remolino de punta en su lado derecho y puntas en las sienes
    for x,y,dx,dy,h,w in((-.070,-.060,-.020,-.020,.082,.0200),(-.095,-.045,-.045,-.005,.076,.0190),(-.052,-.085,.012,-.030,.070,.0180),(-.080,-.090,-.022,-.034,.064,.0180),(-.105,-.015,-.045,.020,.066,.0180),(.080,-.070,.028,-.024,.056,.0180)):
        p.mechon([p.alto(x,y,.006),p.alto(x+dx*.25,y+dy*.25,h*.45),p.alto(x+dx*.62,y+dy*.62,h*.80),p.alto(x+dx,y+dy,h)],w,w*.55,0,n=8,m=8,N=(0,1,0) if abs(dx)<abs(dy) else (1,0,.2),luz=.10)
    for sg in(1,-1):
        for a,p0,p1,w,h in((60,58,82,.0205,.046),(70,62,89,.0225,.053),(82,60,86,.0230,.050)): p.mechon(p.esf(sg*(a+np.array([-3,0,3,5])),np.array([p0,p0+(p1-p0)*.4,p0+(p1-p0)*.75,p1]),np.array([.006,.026,.036,h])),w,w*.48,0,n=8,m=8,luz=.05)
    return p
HACE={"Albert":albert,"JoanRamon":joanramon,"Lisboa":lisboa}
