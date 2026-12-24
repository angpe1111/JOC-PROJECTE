# Cuerpos: torso, mangas, capucha, brazos con manos, pantalon y zapatos. Coordenadas de mundo (mira a -Y)
from base import *
DZ=V(0,-.075,1.303)      # de la cabeza (barbilla en 0) al mundo
S_=V(.235,-.085,1.13); E_=V(.350,-.090,.925); W_=V(.398,-.135,.705)
def loft(filas):
    """columna con secciones (z,cx,cy,a,b,n) -> funcion de distancia (sin tapas)"""
    t=list(zip(*filas)); cx,cy,a,b,n=[tabla(t[0],t[i]) for i in range(1,6)]
    def f(P):
        z=P[:,2]; A,B,N=a(z),b(z),n(z); q=(np.abs((P[:,0]-cx(z))/A)**N+np.abs((P[:,1]-cy(z))/B)**N)**(1/N); return ((q-1)*np.minimum(A,B)*.95).astype(F4)
    f.cx,f.cy,f.a,f.b,f.n=cx,cy,a,b,n; return f
def eje(P,Q):
    """parametro y distancia radial respecto a una polilinea suave"""
    return poli(P,Q)
# ---------------------------------------------------------------- mano (lado x>0)
def _dedo(k,L,ang,ab):
    p=[np.array(k,float)]
    for l,a in zip(L,ang): a=np.radians(a); b=np.radians(ab); p.append(p[-1]+l*np.array([-np.sin(a),np.sin(b)*np.cos(a),-np.cos(b)*np.cos(a)]))
    return np.array(p,F4)
DEDOS={"Index":(_dedo((.410,-.218,.560),(.054,.038,.028),(10,30,44),-5),.0238),"Middle":(_dedo((.417,-.168,.552),(.058,.042,.030),(15,36,52),-1),.0244),
       "Ring":(_dedo((.413,-.119,.556),(.054,.039,.028),(20,44,60),3),.0234),"Pinky":(_dedo((.403,-.075,.570),(.043,.031,.024),(24,48,64),8),.0208)}
PULGAR=np.array([(.378,-.198,.640),(.352,-.226,.592),(.332,-.232,.553),(.316,-.232,.522)],F4)
def mano(P,gordo=1.):
    d=None; g=gordo
    for n,(p,r) in DEDOS.items():
        m=cono(P,W_+V(0,(p[0][1]+.135)*.35,.004),p[0],.031*g,.0285*g); d=m if d is None else smin(d,m,.030)
    d=smin(d,cono(P,(.392,-.160,.690),(.372,-.196,.640),.030*g,.030*g),.030)
    d=smax(d,-elip(P,(.372,-.140,.612),(.012,.050,.050)),.020)       # hueco de la palma
    fd=np.full(len(P),9.,F4)
    for n,(p,r) in DEDOS.items():
        r=r*g; e=cono(P,p[0],p[1],r*1.04,r*.98); e=smin(e,cono(P,p[1],p[2],r*1.0,r*.93),.006); e=smin(e,cono(P,p[2],p[3],r*.95,r*.86),.006); fd=smin(fd,e,.0035)
    d=smin(d,fd,.016); q=PULGAR; t=cono(P,q[0],q[1],.031*g,.0265*g); t=smin(t,cono(P,q[1],q[2],.0265*g,.0245*g),.008); t=smin(t,cono(P,q[2],q[3],.0250*g,.0215*g),.006)
    return smin(d,t,.020)
HOMBRO=V(.212,-.088,1.112)
def brazo(P,g=1.,gm=1.,desde=0.):
    """brazo con mano, piel; 'desde' (0 hombro - 1 codo) corta lo que tapa la manga"""
    a=HOMBRO; m=E_+(W_-E_)*.34+V(.004,0,0); d=cono(P,a,E_,.062*g,.059*g); d=smin(d,cono(P,E_,m,.059*g,.063*g),.03); d=smin(d,cono(P,m,W_,.063*g,.043*g),.035)
    M=P[:,2]<.76
    if M.any(): d[M]=smin(d[M],mano(P[M],gm),.022)
    if desde: u=(E_-a)/np.linalg.norm(E_-a); d=smax(d,(a+(E_-a)*desde-P)@u,.01)
    return d
# ---------------------------------------------------------------- piezas de ropa
def corte(fin):
    """punto y direccion donde acaba la manga (0-1 hombro-codo, 1-2 codo-muneca)"""
    F=HOMBRO+(E_-HOMBRO)*fin if fin<=1 else E_+(W_-E_)*(fin-1); a,b=(HOMBRO,E_) if fin<=1 else (E_,W_); return F,(b-a)/np.linalg.norm(b-a)
def manga(P,r0,r1,fin,rf=None,puno=0,rp=0,frunce=0,**k):
    """volumen de la manga, macizo"""
    F,u=corte(fin); rm=rf or (r0+r1)/2; h=(P-F)@u
    d=cono(P,HOMBRO,E_ if fin>1 else F,r0,rm if fin>1 else r1)
    if fin>1: d=smin(d,cono(P,E_,F,rm,r1),.03)
    if frunce:                                                                # tela recogida encima del puno
        q=P-F-h[:,None]*u; an=np.arctan2(q[:,1],q[:,0]); v=paso(h,-puno-.150,-puno-.100)*(1-paso(h,-puno-.012,-puno+.004)); d=d-frunce*v*(.6+np.sin(h*2*np.pi/.047+1.5*np.sin(an+.6)+.9*np.sin(2*an+.4))*(.75+.45*np.sin(an*1.0+h*31)))
    if puno: d=smin(smax(d,h+puno,.016),smax(cono(P,F-u*(puno+.02),F+u*.04,rp*1.02,rp*.97),h,.010),.007)
    else: d=smax(d,h,.008)
    return d
def hueco_manga(P,r1,fin,grosor=.013,hondo=.055,**k): F,u=corte(fin); return smax(cono(P,F-u*.14,F+u*.1,r1-grosor,r1-grosor),-((P-F)@u)-hondo,.012)
def une_mangas(tor,mg,tra=(.060,1.182,.074,.076)):
    """torso + trapecio + mangas en una sola piel: hombro en caida por arriba y sisa cerrada por abajo"""
    x,z,ra,rb=tra
    def f(P,partes=False):
        Q=P.copy(); Q[:,0]=np.abs(Q[:,0]); dt=smin(tor(P),cono(Q,(x,-.102,z),HOMBRO+V(-.004,0,.006),ra,rb),.05); dm=manga(Q,**mg)
        if partes: return dt,dm
        k=.020+.050*paso(P[:,2],1.0,1.11); return smin(dt,dm,k)
    return f
def torso_camiseta(filas,mg,cuello=(.122,.118),alto=1.262,cae=.043,hem=.585,tra=(.060,1.182,.074,.076)):
    """camiseta de cuello redondo: el escote cae por delante inclinando la parte de arriba del torso"""
    T0=loft(filas)
    def inc(P): Q=P.copy(); Q[:,2]=P[:,2]+cae*paso(-(P[:,1]+.120),-.14,.13)*paso(P[:,2],1.0,1.15); return Q
    T=lambda P: T0(inc(P)); T.a,T.b,T.cy=T0.a,T0.b,T0.cy
    U=une_mangas(lambda P: smax(T(P),inc(P)[:,2]-1.31,.02),mg,tra)
    def f(P):
        d=smax(U(P),hem-P[:,2],.010); Q=P.copy(); Q[:,0]=np.abs(Q[:,0]); d=smax(d,-hueco_manga(Q,**mg),.005)
        q=P-V(0,-.122,0); c=(np.sqrt((q[:,0]/cuello[0])**2+(q[:,1]/cuello[1])**2)-1)*min(cuello); z=inc(P)[:,2]
        d=smax(d,z-alto-1.2*np.maximum(c-.020,0),.010); m=P[:,2]>1.08; cu_=smax(np.abs(c-.004)-.0085,np.abs(z-alto+.006)-.0125,.007); d[m]=smin(d[m],cu_[m],.007)         # canale del cuello
        d=smax(d,-smax(c+.0045,-(z-alto+.085),.02),.006); return smax(d,-smax(T0(P)+.020,P[:,2]-hem-.035,.01),.006)
    f.T=T; f.U=U; return f
def poligono(x,z,C):
    """distancia con signo (dentro negativa) a un poligono 2D"""
    C=np.asarray(C,F4); d=np.full(len(x),9.,F4); ins=np.zeros(len(x),bool); n=len(C)
    for i in range(n):
        a,b=C[i],C[(i+1)%n]; e=b-a; qx,qz=x-a[0],z-a[1]; t=np.clip((qx*e[0]+qz*e[1])/max(float(e@e),1e-12),0,1); d=np.minimum(d,np.hypot(qx-t*e[0],qz-t*e[1])); k=(a[1]>z)!=(b[1]>z); ins^=k&(x<e[0]*(z-a[1])/(e[1] if e[1]!=0 else 1e-9)+a[0])
    return np.where(ins,-d,d).astype(F4)
BOLSILLO=np.array([(-.202,.640),(.202,.640),(.203,.702),(.196,.722),(.152,.806),(.134,.824),(.118,.828),(-.118,.828),(-.134,.824),(-.152,.806),(-.196,.722),(-.203,.702)],F4)
def sudadera(filas,mg,cerrada=False):
    T=loft(filas); U=une_mangas(lambda P: smax(T(P),P[:,2]-1.20,.02),mg)
    def f(P):
        d=smax(U(P),.565-P[:,2],.010); d=smax(d,P[:,2]-1.215,.02); d=d+.004*np.exp(-((P[:,2]-.655)/.006)**2)*(np.abs(P[:,0])<.26)
        if cerrada:                                      # sin cremallera y con bolsillo canguro en relieve
            m=(P[:,1]<-.12)&(np.abs(P[:,0])<.25)&(P[:,2]>.60)&(P[:,2]<.88)
            if m.any(): sd=poligono(P[m,0],P[m,2],BOLSILLO); g=paso(P[m,2],.652,.662); d[m]=d[m]-g*(.0055*paso(-sd,-.0010,.0045)+.010*paso(-sd,.0,.060)-.0016*np.exp(-((sd+.0135)/.0022)**2))
            return smax(d,-smax(T(P)+.022,P[:,2]-.60,.01),.006)
        v=np.abs(P[:,0])-np.clip((P[:,2]-1.065)*.80,0,.12); d=smax(d,-smax(smax(v,1.065-P[:,2],.006),P[:,1]+.10,.01),.008)
        return smax(d,-smax(T(P)+.022,P[:,2]-.60,.01),.006)
    f.T=T; f.U=U; return f
def pantalon(cad,mus,rod,baj,bajo=.105,tiro=.455,vuelta=0,cy=-.115,gordo=.010):
    H=loft([(.36,0,cy,cad*.96,.135,2.3),(.46,0,cy,cad,.150,2.35),(.55,0,cy,cad*.97,.150,2.4),(.66,0,cy,cad*.90,.140,2.4)])
    K=[V(.112,cy,.475),V(.134,-.116,.315),V(.152,-.088,bajo)]
    def f(P):
        Q=P.copy(); Q[:,0]=np.abs(Q[:,0]); d=smax(H(P),tiro-.01-P[:,2]+.35*np.maximum(.11-Q[:,0],0)*0,.05); d=smax(d,P[:,2]-.64,.01)
        l=smin(cono(Q,K[0],K[1],mus,rod),cono(Q,K[1],K[2],rod,baj),.03); d=smin(d,l,.045)
        u=(K[2]-K[1])/np.linalg.norm(K[2]-K[1]); h=(Q-K[2])@u; d=smax(d,h,.008)
        if vuelta: d=smin(d,smax(np.abs(h+vuelta/2)-vuelta/2,cono(Q,K[1],K[2]+u*.05,baj+gordo,baj+gordo+.002),.008),.004)
        return smax(d,-smax(cono(Q,K[1],K[2]+u*.05,baj-.016,baj-.016),-h-.05,.01),.005)
    f.K=K; f.H=H; return f
class Pie:
    """zapatilla en su sistema: u hacia la punta, v hacia fuera, z arriba"""
    def __init__(s,largo=.37,ancho=1.,alto=1.,suela=.036,ang=10,origen=(.146,.022)):
        a=np.radians(ang); s.f=V(np.sin(a),-np.cos(a),0); s.l=V(np.cos(a),np.sin(a),0); s.o=V(*origen,0); s.L=largo; L=largo
        U=np.array([0,.06,.16,.30,.45,.60,.74,.86,.95,1.0])*L; s.w=tabla(U,np.array([.040,.050,.057,.057,.060,.070,.074,.066,.050,.030])*ancho); s.c=tabla(U,np.array([0,0,0,.001,.004,.006,.004,-.001,-.006,-.010])*ancho)
        s.h=tabla(U,np.array([.104,.128,.148,.152,.138,.112,.092,.082,.066,.040])*alto); s.su=suela; s.e=alto; s.an=ancho
    def loc(s,P): q=P-s.o; return np.stack([q@s.f,q@s.l,q[:,2]],1)
    def planta(s,u,v,mas=0):
        """distancia 2D con signo al contorno de la planta (tabla suavizada)"""
        if not hasattr(s,"tab"):
            L=s.L; a=L*(.5-.5*np.cos(np.linspace(0,np.pi,90))); w=s.w(a)*np.clip(1-(np.maximum(a-.76*L,0)/(.24*L))**2.3,0,1)**.5*np.clip(1-(np.maximum(.10*L-a,0)/(.10*L))**2.2,0,1)**.5/np.where(a>.76*L,s.w(a)/s.w(.76*L),1); c=s.c(a); C=np.concatenate([np.stack([a,c+w],1),np.stack([a,c-w],1)[::-1][1:-1]]).astype(F4)
            s.ps=.0025; s.u0,s.v0=-.08,-.17; U=np.arange(s.u0,L+.08,s.ps); W=np.arange(s.v0,.17,s.ps); s.nu,s.nv=len(U),len(W); p=np.stack(np.meshgrid(U,W,indexing='ij'),-1).reshape(-1,2).astype(F4); d=np.full(len(p),9.,F4); ins=np.zeros(len(p),bool); n=len(C)
            for i in range(n):
                A,B=C[i],C[(i+1)%n]; e=B-A; q=p-A; t=np.clip((q@e)/max(float(e@e),1e-12),0,1); r=q-t[:,None]*e; d=np.minimum(d,(r*r).sum(1)); k=(A[1]>p[:,1])!=(B[1]>p[:,1]); ins^=k&(p[:,0]<(B[0]-A[0])*(p[:,1]-A[1])/((B[1]-A[1]) if B[1]!=A[1] else 1e-9)+A[0])
            T=(np.where(ins,-1,1)*np.sqrt(d)).reshape(s.nu,s.nv)
            for _ in range(7): T[1:-1]=.25*T[:-2]+.5*T[1:-1]+.25*T[2:]; T[:,1:-1]=.25*T[:,:-2]+.5*T[:,1:-1]+.25*T[:,2:]
            s.tab=T.astype(F4)
        x=np.clip((u-s.u0)/s.ps,0,s.nu-1.01); y=np.clip((v-s.v0)/s.ps,0,s.nv-1.01); i=x.astype(int); j=y.astype(int); fx=(x-i).astype(F4); fy=(y-j).astype(F4); T=s.tab
        return (T[i,j]*(1-fx)+T[i+1,j]*fx)*(1-fy)+(T[i,j+1]*(1-fx)+T[i+1,j+1]*fx)*fy-mas
    def forma(s,P):
        q=s.loc(P); u,v,z=q[:,0],q[:,1],q[:,2]; L=s.L; uu=np.clip(u,0,L); w=s.w(uu); h=s.h(uu); z0=s.su*.6; pl=s.planta(u,v,.001); lat=1+np.minimum(pl,.06)/(w*1.0); e=np.sqrt(np.maximum(lat,0)**2.4+np.abs(np.maximum(z-z0,0)/(h-z0))**2.2+1e-9); du=np.zeros_like(u)
        d=(e-1)*np.minimum(w,h)*.8; d=smax(d,z0-z,.004); d=np.where(du>0,np.sqrt(du*du+np.maximum(d,0)**2),d); return d.astype(F4),u,v,z
    def zapato(s,P,puntera=.72,lengua=True):
        d,u,v,z=s.forma(P); L=s.L; c=s.c(np.clip(u,0,L))
        d=d-.0035*paso(u,L*puntera-.004,L*puntera+.004)*paso(.075-z,-.01,.01)-.003*paso(-u,-L*.20-.004,-L*.20+.004)          # puntera y talon en relieve
        su=smax(s.planta(u,v,.010),np.abs(z-s.su*.5)-s.su*.5,.010); su=su+.0022*np.exp(-((z-s.su*.62)/.0025)**2); d=np.minimum(d,su) if False else smin(d,su,.004)
        # boca del zapato
        b=elip(np.stack([u,v,z],1),(L*.21,0,.175*s.e),(.066,.046*s.an+.004,.062*s.e)); d=smax(d,-b,.008)
        if lengua: d=smin(d,elip(np.stack([u,v,z],1),(L*.40,.002,.148*s.e),(.036,.036*s.an,.030),rot(ey=38)),.008)
        return d
    def cordones(s,n=5,desde=0):
        """curvas de los cordones (polilineas en mundo); desde: por donde asoma el bajo del pantalon"""
        L=s.L; R=[]; a0=max(L*.43,desde); a1=max(L*.66,a0+.040); n=min(n,int((a1-a0)/.0165)+1)
        def sube(u,v,mas=.004):
            z=np.linspace(.24,.03,140); P=s.o+u*s.f+v*s.l+np.outer(z,V(0,0,1)); d=s.zapato(P.astype(F4)); i=int(np.argmax(d<0)) if (d<0).any() else 60; return s.o+u*s.f+v*s.l+V(0,0,z[i]+mas)
        us=np.linspace(a0,a1,n); an=np.linspace(.034,.028,n)*s.an
        for i in range(n): R.append([sube(us[i],-an[i]),sube(us[i],-an[i]*.45,.006),sube(us[i],an[i]*.45,.006),sube(us[i],an[i])])
        for i in range(n-1): R.append([sube(us[i],-an[i],.002),sube((us[i]+us[i+1])/2,0,.004),sube(us[i+1],an[i+1],.002)]); R.append([sube(us[i],an[i],.002),sube((us[i]+us[i+1])/2,0,.004),sube(us[i+1],-an[i+1],.002)])
        u0=us[0]-.004; c=sube(u0,0,.009)
        for g in(1,-1): R.append([c,sube(u0-.006,.020*g,.013),sube(u0+.004,.040*g*s.an,.010),sube(u0+.020,.034*g*s.an,.008),sube(u0+.012,.012*g,.010),c]); R.append([c,sube(u0+.022,.014*g,.007),sube(u0+.046,.026*g*s.an,.006)])
        return [np.array(r,F4) for r in R]
def capucha(cerrada=False):
    """capucha caida: dos bandas que bajan en V hasta la cremallera, sube por los lados del cuello y cuelga por detras"""
    if cerrada: return capucha_cerrada()
    A=loft([(1.00,0,-.105,.190,.150,2.2),(1.06,0,-.104,.202,.170,2.2),(1.12,0,-.098,.212,.182,2.2),(1.18,0,-.086,.212,.188,2.2),(1.24,0,-.072,.200,.184,2.15),(1.30,0,-.058,.180,.168,2.1),(1.37,0,-.046,.160,.150,2.0)])
    B=loft([(1.00,0,-.105,.145,.110,2.1),(1.12,0,-.100,.146,.120,2.1),(1.20,0,-.092,.146,.132,2.1),(1.28,0,-.076,.144,.136,2.05),(1.37,0,-.060,.142,.138,2.0)]); w=tabla([1.0,1.05,1.08,1.14,1.20,1.26,1.36],[0,.003,.018,.054,.088,.116,.140]); low=tabla([0,.02,.085,.13,.165,.205,.30],[1.036,1.050,1.092,1.128,1.160,1.190,1.20])
    def f(P):
        x=np.abs(P[:,0]); y,z=P[:,1],P[:,2]; an=np.arctan2(x,-(y+.085)); alto=1.258+.088*paso(an,.75,2.25)-.014*paso(an,2.4,3.1); q=paso(an,1.35,2.2); d=smax(A(P),z-alto,.045); d=smax(d,(low(x)*(1-q)+1.165*q-z)*.75,.022)
        bolsa=smin(elip(P,(0,.080,1.190),(.150,.062,.105)),elip(P,(0,.098,1.105),(.085,.044,.075)),.07); bolsa=bolsa+.004*np.exp(-(x/.012)**2)*paso(-z,-1.20,-1.10); d=smin(d,bolsa,.045)
        d=d-.003*np.sin(an*5+z*34)*paso(an,.8,1.4)*(1-paso(an,2.2,2.8)); d=smax(d,-smax(B(P),1.085-z+.10*paso(an,1.2,2.4),.03),.026); return smax(d,-smax(x-w(z),y+.10,.02),.020)
    return f
def capucha_cerrada():
    """la de una sudadera sin cremallera: mas ancha, la V se cierra alta y deja sitio al panuelo"""
    A=loft([(1.02,0,-.108,.196,.158,2.2),(1.08,0,-.108,.214,.180,2.2),(1.14,0,-.102,.230,.196,2.2),(1.20,0,-.090,.232,.202,2.2),(1.26,0,-.076,.218,.198,2.15),(1.32,0,-.062,.198,.182,2.1),(1.39,0,-.050,.176,.164,2.0)])
    B=loft([(1.02,0,-.108,.150,.118,2.1),(1.14,0,-.106,.160,.136,2.1),(1.22,0,-.096,.164,.150,2.1),(1.30,0,-.080,.160,.152,2.05),(1.39,0,-.064,.156,.152,2.0)]); w=tabla([1.0,1.098,1.112,1.145,1.19,1.24,1.30,1.39],[0,.0,.006,.036,.078,.112,.138,.160]); low=tabla([0,.02,.085,.13,.165,.205,.30],[1.052,1.058,1.090,1.122,1.152,1.184,1.20])
    def f(P):
        x=np.abs(P[:,0]); y,z=P[:,1],P[:,2]; an=np.arctan2(x,-(y+.088)); alto=1.268+.092*paso(an,.75,2.25)-.014*paso(an,2.4,3.1); q=paso(an,1.35,2.2); d=smax(A(P),z-alto,.045); d=smax(d,(low(x)*(1-q)+1.165*q-z)*.75,.022)
        bolsa=smin(elip(P,(0,.082,1.190),(.158,.062,.105)),elip(P,(0,.098,1.105),(.088,.044,.075)),.07); bolsa=bolsa+.004*np.exp(-(x/.012)**2)*paso(-z,-1.20,-1.10); d=smin(d,bolsa,.045)
        d=d-.0032*np.sin(an*5+z*34)*paso(an,.8,1.4)*(1-paso(an,2.2,2.8)); d=d+.0022*np.exp(-((x-w(z)-.020)/.0030)**2)*(y<-.12)*paso(z,1.09,1.12)          # pespunte del borde
        d=smax(d,-smax(B(P),1.150-z+.05*paso(an,1.2,2.4),.03),.026); return smax(d,-smax(x-w(z),y+.10,.02),.016)
    return f
def panuelo():
    """panuelo de tubo al cuello: arrugado en pliegues que caen hacia delante"""
    T=loft([(1.04,0,-.116,.100,.136,2.1),(1.10,0,-.117,.124,.146,2.1),(1.15,0,-.116,.146,.153,2.1),(1.20,0,-.111,.157,.156,2.1),(1.25,0,-.102,.160,.156,2.1),(1.30,0,-.090,.153,.150,2.05),(1.36,0,-.076,.143,.138,2.0),(1.43,0,-.066,.134,.130,2.0)])
    def f(P):
        x,y,z=P[:,0],P[:,1],P[:,2]; an=np.arctan2(np.abs(x),-(y+.098)); top=1.293+.078*paso(an,.45,2.5); h=z-top; t=T(P); s=h+.074*np.cos(an)*(1-paso(an,1.5,2.4))+.016*np.sin(2.3*an+x*9+.6); a=np.sin(2*np.pi*s/.076); s2=h-.030*np.cos(an)+.022*np.sin(3.2*an-x*13+1.1); b=np.sin(2*np.pi*s2/.118+.8); d=t+.003-(.0125*(.5+.5*a)**1.3+.0060*(.5+.5*b))*paso(-h,.000,.026)
        d=smax(d,h,.016); return smax(smax(d,-smax(t+.017,-h-.050,.01),.009),1.07-z,.01)
    return f
def guante(g,gm):
    """guante sin dedos: la piel hinchada 6 mm, cortada en los nudillos, con correa en la muneca y ventana en el dorso"""
    k=.0060; m=E_+(W_-E_)*.34+V(.004,0,0); u=(W_-E_)/np.linalg.norm(W_-E_)
    def f(P):
        d=None; h=(P-W_)@u; ant=cono(P,m,W_,.063*g,.043*g)
        for p,r in DEDOS.values():
            q=cono(P,W_+V(0,(p[0][1]+.135)*.35,.004),p[0],.031*gm+k,.0285*gm+k); d=q if d is None else smin(d,q,.030)
        d=smin(d,cono(P,(.392,-.160,.690),(.372,-.196,.640),.030*gm+k,.030*gm+k),.030); d=smax(d,-elip(P,(.372,-.140,.612),(.012,.050,.050)),.020); d=smin(d,ant-k,.022)
        fd=np.full(len(P),9.,F4)
        for p,r in DEDOS.values():
            v=(p[1]-p[0])/np.linalg.norm(p[1]-p[0]); c=p[0]+(p[1]-p[0])*.60; e=smax(cono(P,p[0],c+v*.03,r*gm*1.04+k*.85,r*gm+k*.85),(P-c)@v,.005); e=e-.0016*np.exp(-(((P-c)@v+.0065)/.0026)**2); fd=smin(fd,e,.0035)
        d=smin(d,fd,.014); q=PULGAR; v=(q[2]-q[1])/np.linalg.norm(q[2]-q[1]); c=q[1]+(q[2]-q[1])*.45; e=smax(smin(cono(P,q[0],q[1],.031*gm+k,.0265*gm+k),cono(P,q[1],c+v*.03,.0265*gm+k,.0255*gm+k),.008),(P-c)@v,.005); e=e-.0016*np.exp(-(((P-c)@v+.0065)/.0026)**2); d=smin(d,e,.020)
        an=np.arctan2(P[:,1]+.135,P[:,0]-.398); co=smax(np.abs(h+.050)-.0345,ant-k-.0088-.0036*(1-paso(np.abs(an+.35)-.62,-.03,.03))*(1-paso(np.abs(h+.050)-.026,-.003,.003)),.006); d=smin(d,co,.004); d=smax(d,-(h+.0845),.004)          # correa con su solapa
        e=np.sqrt(np.sqrt(((P[:,1]+.146)/.0385)**4+((P[:,2]-.646)/.0275)**4))-1; e=np.where(P[:,0]>.40,e*.022,9.).astype(F4); d=d-.0022*np.exp(-((e-.0050)/.0032)**2); return smax(d,-e,.004)
    return f
CUERPOS={
"Raul":dict(tipo="sudadera",cerrada=True,torso=[(.560,0,-.118,.206,.158,2.35),(.600,0,-.118,.213,.164,2.35),(.640,0,-.120,.217,.169,2.35),(.675,0,-.124,.238,.192,2.35),(.74,0,-.126,.245,.200,2.3),(.85,0,-.124,.238,.194,2.3),(.97,0,-.118,.232,.180,2.3),(1.06,0,-.112,.226,.165,2.25),(1.13,0,-.106,.204,.146,2.2),(1.19,0,-.102,.152,.124,2.1),(1.25,0,-.10,.10,.10,2.0)],
   pantalon=dict(cad=.198,mus=.106,rod=.093,baj=.090,bajo=.098,vuelta=.076,gordo=.015),manga=dict(r0=.088,r1=.095,fin=1.19,rf=.094,puno=.056,rp=.0815,frunce=.0050),brazo=(.98,.98),desde=.75,pie=dict(largo=.395,ancho=1.22,alto=1.10,suela=.046)),
"Clement":dict(tipo="sudadera",torso=[(.560,0,-.118,.196,.150,2.3),(.600,0,-.118,.203,.156,2.3),(.640,0,-.120,.206,.160,2.3),(.675,0,-.124,.226,.182,2.3),(.74,0,-.126,.232,.190,2.25),(.85,0,-.124,.226,.184,2.25),(.97,0,-.118,.224,.172,2.25),(1.06,0,-.112,.222,.160,2.25),(1.13,0,-.106,.200,.142,2.2),(1.19,0,-.102,.150,.122,2.1),(1.25,0,-.10,.10,.10,2.0)],
   pantalon=dict(cad=.186,mus=.098,rod=.083,baj=.080),manga=dict(r0=.084,r1=.086,fin=1.16,rf=.086,puno=.050,rp=.0745,frunce=.0042),brazo=(.95,.95),desde=.75,pie=dict(largo=.385,ancho=1.17,alto=1.10,suela=.038)),
"Albert":dict(tipo="camiseta",torso=[(.560,0,-.120,.214,.168,2.35),(.62,0,-.121,.217,.172,2.35),(.75,0,-.126,.224,.184,2.3),(.90,0,-.122,.224,.180,2.3),(1.02,0,-.114,.226,.170,2.3),(1.10,0,-.108,.220,.154,2.25),(1.17,0,-.108,.190,.144,2.15),(1.225,0,-.114,.150,.134,2.05),(1.30,0,-.120,.128,.124,2.0)],
   manga=dict(r0=.088,r1=.099,fin=.84),pantalon=dict(cad=.196,mus=.106,rod=.088,baj=.084,vuelta=.042),brazo=(1.08,1.04),desde=.45,pie=dict(largo=.39,ancho=1.20,alto=1.12,suela=.042)),
"JoanRamon":dict(tipo="camiseta",torso=[(.560,0,-.118,.190,.146,2.3),(.62,0,-.119,.193,.150,2.3),(.75,0,-.121,.196,.156,2.3),(.90,0,-.116,.200,.156,2.3),(1.02,0,-.110,.210,.156,2.3),(1.10,0,-.106,.208,.146,2.25),(1.17,0,-.107,.180,.138,2.15),(1.225,0,-.113,.142,.128,2.05),(1.30,0,-.120,.122,.118,2.0)],
   manga=dict(r0=.080,r1=.086,fin=.78),pantalon=dict(cad=.176,mus=.088,rod=.074,baj=.070),brazo=(.90,.96),desde=.42,pie=dict(largo=.395,ancho=1.14,alto=1.05,suela=.046),cuello=(.119,.115)),
"Lisboa":dict(tipo="camiseta",torso=[(.535,0,-.120,.222,.172,2.4),(.60,0,-.121,.224,.176,2.4),(.75,0,-.123,.224,.180,2.35),(.90,0,-.119,.224,.174,2.35),(1.02,0,-.112,.228,.166,2.3),(1.10,0,-.107,.222,.152,2.25),(1.17,0,-.108,.192,.142,2.15),(1.225,0,-.114,.150,.132,2.05),(1.30,0,-.120,.128,.124,2.0)],hem=.560,
   manga=dict(r0=.092,r1=.112,fin=1.0),larga=dict(r0=.071,r1=.062,fin=2.0,rf=.072,puno=.036,rp=.0530,frunce=.003),pantalon=dict(cad=.194,mus=.108,rod=.100,baj=.106,bajo=.085),brazo=(.90,.95),desde=1.87,pie=dict(largo=.39,ancho=1.18,alto=1.10,suela=.044)),
}
def piezas(nombre):
    """lista de (nombre, parte, funcion, caja, paso, espejo)"""
    c=CUERPOS[nombre]; R=[]; g,gm=c["brazo"]; ds=c["desde"]
    if ds>1: F,u=corte(ds); br=lambda P,F=F,u=u: smax(brazo(P,g,gm),(F-P)@u,.01)
    else: br=lambda P: brazo(P,g,gm,ds)
    R.append(("brazo","Piel",br,((.16,-.36,.40),(.52,.06,1.20)),.0035,True)); cj=((-.50,-.36,.50),(.50,.14,1.34))
    if c["tipo"]=="camiseta":
        R.append(("torso","Camiseta",torso_camiseta(c["torso"],c["manga"],cuello=c.get("cuello",(.124,.120)),hem=c.get("hem",.585)),cj,.0045,False))
        if "larga" in c: l=c["larga"]; F,u=corte(.62); R.append(("larga","Mangas",lambda P,F=F,u=u:smax(manga(P,**l),(F-P)@u,.01),((.08,-.30,.62),(.54,.08,1.16)),.004,True))
    else:
        ce=c.get("cerrada",False); R.append(("torso","Sudadera",sudadera(c["torso"],c["manga"],ce),cj,.0045,False)); R.append(("capucha","Sudadera",capucha(ce),((-.30,-.36,.98),(.30,.22,1.42)),.0045,False))
        if ce: R.append(("panuelo","Panuelo",panuelo(),((-.22,-.32,1.05),(.22,.12,1.44)),.0036,False)); R.append(("guante","Guantes",guante(g,gm),((.27,-.31,.44),(.50,.02,.86)),.0032,True))
        else: I=loft([(z,cx,cy,a-.022,b-.022,n) for z,cx,cy,a,b,n in c["torso"]]); R.append(("interior","Extras",lambda P:smax(smax(I(P),P[:,2]-1.225,.02),1.0-P[:,2],.01),((-.25,-.34,.95),(.25,.10,1.28)),.006,False))
    pa=c["pantalon"]; R.append(("pantalon","Pantalon",pantalon(**pa),((-.32,-.32,.03),(.32,.10,.70)),.0045,False))
    pie=Pie(**c["pie"]); R.append(("zapato","Zapatos",pie.zapato,((-.01,-.44,-.01),(.36,.10,.27)),.0038,True))
    return R
def cordones(nombre):
    """las curvas de los cordones, desde donde asoma el bajo del pantalon"""
    c=CUERPOS[nombre]; pie=Pie(**c["pie"]); pa=c["pantalon"]; return pie.cordones(desde=float((V(.152,-.088,0)-pie.o)@pie.f)+pa["baj"]+(.012 if pa.get("vuelta") else 0)+.014)
