# Cabezas: cada una con su craneo, nariz, ojos, boca y orejas. Mira hacia -Y; z=0 es la barbilla.
from base import *
K=.00151
# perfil comun (valores reales de la piel); cada ficha los retoca
def perfil(H,frente,cara,nuca,menton=0,papada=0,baja=0):
    """frente: abombado de la frente; cara: cuanto sobresale la cara; nuca: cuanto sobresale la nuca; menton: hacia delante"""
    k=H/.61; F=frente; C=cara; N=nuca; M=menton
    yf=[(0,-.215-M),(.018,-.262-M),(.045,-.296-M),(.09,-.312-M*.8-C),(.13,-.312-C-M*.3),(.17,-.316-C),(.21,-.314-C),(.30,-.302-C),(.37,-.314-C*.7-F*.4),(.43,-.310-F),(.48,-.292-F),(.525,-.258-F*.9),(.56,-.212-F*.7),(.588,-.150-F*.4),(.61,-.09)]
    yb=[(0,-.110),(.05,-.055),(.10,.000),(.16,.070+N*.3),(.22,.135+N*.6),(.30,.188+N),(.38,.208+N),(.45,.202+N),(.50,.184+N*.9),(.54,.152+N*.7),(.575,.105+N*.5),(.61,.03)]
    b=lambda z: z*k if z*k<.36 else .36+(z*k-.36)*(1-baja/(H-.36))                 # baja: craneo mas bajo para dejar sitio al pelo
    return dict(H=H-baja,yf=[(b(z),y) for z,y in yf],yb=[(b(z),y) for z,y in yb],yc=[(0,-.165),(.10*k,-.145),(.20*k,-.085),(.32*k,-.045),(H-baja,-.03)])
FICHAS={
"Clement":dict(p=2.2,**perfil(.61,.004,.008,.004),
  a=[(0,.205),(.05,.219),(.09,.222),(.16,.214),(.25,.212),(.38,.222),(.50,.225),(.61,.222)], n=[(0,2.1),(.12,2.35),(.25,2.5),(.40,2.4),(.61,2.1)],
  ojo=dict(x=.093,z=.310,r=.0530,sale=.018,sup=39,inf=-34,cae=0),
  nariz=dict(z=.234,sale=.090,r=(.0600,.056,.0510),puente=(.345,.019,.034),ala=(.041,.034)),
  boca=dict(z=.136,ancho=.100,curva=.025,labio=.010), ceja=dict(pts=[(.036,.392),(.088,.408),(.148,.368)],r=(.017,.021,.013),sale=.007),
  oreja=dict(z=.247,y=.005,alto=.080,ancho=.056,abre=52,incl=-8), mofletes=.012, barbilla=.010),
"Albert":dict(p=2.25,**perfil(.60,.002,.012,.0,baja=.040),
  a=[(0,.190),(.046,.197),(.09,.198),(.142,.188),(.22,.180),(.30,.181),(.36,.186),(.44,.197),(.50,.203),(.60,.20)], n=[(0,2.2),(.12,2.4),(.25,2.55),(.40,2.4),(.60,2.1)],
  ojo=dict(x=.080,z=.302,r=.0500,sale=.018,sup=44,inf=-37,cae=0),
  nariz=dict(z=.226,sale=.082,r=(.0600,.054,.0470),puente=(.332,.018,.031),ala=(.044,.031)),
  boca=dict(z=.150,ancho=.090,curva=.022,labio=.010), ceja=dict(pts=[(.030,.378),(.080,.398),(.146,.345)],r=(.017,.021,.012),sale=.008),
  oreja=dict(z=.236,y=.0,alto=.070,ancho=.050,abre=50,incl=-6), mofletes=.014, barbilla=.008),
"JoanRamon":dict(p=2.35,**perfil(.61,-.004,.006,.0,.014,baja=.020),
  a=[(0,.170),(.03,.182),(.08,.188),(.143,.187),(.22,.184),(.315,.184),(.42,.193),(.50,.203),(.60,.20)], n=[(0,2.5),(.08,2.8),(.16,2.75),(.25,2.55),(.40,2.4),(.60,2.1)],
  ojo=dict(x=.081,z=.309,r=.0470,sale=.015,sup=33,inf=-30,cae=-3),
  nariz=dict(z=.218,sale=.090,r=(.0400,.045,.0420),puente=(.350,.021,.030),ala=(.034,.027)),
  boca=dict(z=.138,ancho=.088,curva=.026,labio=.009), ceja=dict(pts=[(.025,.373),(.078,.387),(.142,.356)],r=(.016,.018,.011),sale=.008),
  oreja=dict(z=.262,y=.0,alto=.066,ancho=.046,abre=44,incl=-8), mofletes=.013, barbilla=.013),
"Lisboa":dict(p=2.3,**perfil(.60,.002,-.004,.0,-.006,baja=.035),
  a=[(0,.176),(.03,.188),(.08,.198),(.134,.201),(.21,.199),(.30,.196),(.40,.200),(.48,.206),(.60,.206)], n=[(0,2.1),(.12,2.35),(.25,2.5),(.40,2.4),(.60,2.1)],
  ojo=dict(x=.086,z=.298,r=.0495,sale=.017,sup=29,inf=-29,cae=-2),
  nariz=dict(z=.214,sale=.064,r=(.0370,.040,.0330),puente=(.318,.016,.024),ala=(.030,.024)),
  boca=dict(z=.138,ancho=.074,curva=.015,labio=.013), ceja=dict(pts=[(.026,.3685),(.086,.3755),(.152,.355)],r=(.0135,.0150,.0095),sale=.006),
  oreja=dict(z=.230,y=.0,alto=.062,ancho=.044,abre=40,incl=-6), mofletes=.022, barbilla=.004),
"Raul":dict(p=2.3,**perfil(.61,.002,.006,.004,.004,baja=.030),
  a=[(0,.211),(.022,.2115),(.04,.2055),(.06,.2055),(.08,.2066),(.11,.2077),(.145,.2076),(.18,.206),(.233,.2042),(.295,.201),(.365,.1985),(.43,.203),(.52,.206),(.60,.206)], n=[(0,2.3),(.08,2.55),(.16,2.6),(.25,2.5),(.40,2.4),(.60,2.1)],
  ojo=dict(x=.096,z=.306,r=.0550,sale=.018,sup=41,inf=-38,cae=0),
  nariz=dict(z=.222,sale=.084,r=(.0540,.052,.0430),puente=(.350,.021,.032),ala=(.045,.030)),
  boca=dict(z=.137,ancho=.110,curva=.029,labio=.009), ceja=dict(pts=[(.040,.4035),(.105,.4095),(.170,.366)],r=(.0205,.0235,.0125),sale=.010),
  oreja=dict(z=.229,y=.0,alto=.071,ancho=.051,abre=47,incl=-6), mofletes=.014, barbilla=.013),
}
CP=V(0,-.03,.30)      # centro desde el que se mide el pelo
BORDE={"Clement":[(-9,34),(16,34.5),(26,31.5),(40,30.5),(68,31),(80,36),(72,45),(56,56),(47,64),(48,71),(52,76),(54,85),(60,96),(68,107),(79,111),(88,100),(97,101),(104,116),(122,126),(150,130),(190,130),(190,-9),(-9,-9)],
"Albert":[(-9,54),(14,53.5),(28,55),(38,59),(43,66),(42,75),(41,86),(48,95),(60,109),(70,121),(82,119),(90,104),(98,103),(105,122),(125,134),(150,138),(190,138),(190,-9),(-9,-9)],
"JoanRamon":[(-9,53),(14,53),(28,54),(39,58),(45,66),(47,75),(50,86),(58,96),(68,103),(78,104),(88,97),(97,99),(104,116),(122,127),(150,131),(190,131),(190,-9),(-9,-9)],
"Raul":[(-9,41.5),(16,41.5),(34,42.5),(48,46.5),(57,52),(60,60),(61,68),(65,78),(68,88),(69,107),(80,109),(86,96),(97,93),(106,112),(122,126),(150,133),(190,135),(190,-9),(-9,-9)],
"Lisboa":[(-9,51),(14,51),(28,53),(40,58),(47,66),(50,76),(53,88),(60,100),(68,106),(78,105),(88,97),(97,99),(104,118),(122,130),(150,134),(190,134),(190,-9),(-9,-9)]}
def esfer(P): w=P-CP; r=np.maximum(norma(w),1e-4); return np.degrees(np.arctan2(np.abs(w[:,0]),-w[:,1])),np.degrees(np.arccos(np.clip(w[:,2]/r,-1,1))),r
def dentro2(a,b,L):
    """distancia con signo (positiva dentro) a un poligono 2D, en grados; el azimut se encoge cerca de la coronilla"""
    k=np.clip(np.sin(np.radians(b)),.15,1); d=np.full(len(a),1e9); ins=np.zeros(len(a),bool); n=len(L)
    for i in range(n):
        (x0,y0),(x1,y1)=L[i],L[(i+1)%n]; ex,ey=x1-x0,y1-y0; t=np.clip(((a-x0)*ex+(b-y0)*ey)/(ex*ex+ey*ey),0,1); 
        if not(min(x0,x1)<-5 and max(x0,x1)<-5 or min(x0,x1)>185 or max(y0,y1)<-5): d=np.minimum(d,((a-x0-t*ex)*k)**2+(b-y0-t*ey)**2)
        c=(y0>b)!=(y1>b); ins^=c&(a<(x1-x0)*(b-y0)/((y1-y0) if y1!=y0 else 1e-9)+x0)
    return np.where(ins,1,-1)*np.sqrt(d)
class Cabeza:
    def __init__(s,nombre):
        f=s.f=FICHAS[nombre]; s.H=f["H"]; z=lambda l:([a for a,_ in l],[b for _,b in l]); s.ca,s.cf,s.cb,s.cc,s.cn=[tabla(*z(f[k])) for k in("a","yf","yb","yc","n")]
        s.poly={}; s.prep()
    # ---- craneo liso
    def _F(s,P):
        z=P[:,2]; H=s.H; p=s.f["p"]; zn=np.abs(z/(H*.5)-1); pol=np.sqrt(np.clip(1-np.minimum(zn,1)**p,1e-4,1))
        yc=s.cc(z); a=s.ca(z); pc=(pol**4+.0081)**.25; fr=(yc-s.cf(z))/pc; bk=(s.cb(z)-yc)/pc; y=P[:,1]-yc; b=np.where(y<0,fr,bk); n=s.cn(z); n=np.where(y<0,n,2.15)
        q=(np.abs(P[:,0]/a)**n+np.abs(y/b)**n)**(1/n); return ((q**p+zn**p)**(1/p)-1).astype(F4)
    def craneo(s,P):
        F=s._F(P); return (F/(1+F)*np.sqrt(P[:,0]**2+(P[:,1]-s.cc(P[:,2]))**2+(P[:,2]-s.H*.5)**2)*.92).astype(F4)
    def cara_y(s,x,z,f=None):
        """y de la piel en (x,z) por delante"""
        x=np.atleast_1d(np.asarray(x,F4)); z=np.broadcast_to(np.asarray(z,F4),x.shape); f=f or s.liso; y=np.full(x.shape,-.62,F4)
        for _ in range(60): y=y+np.clip(f(np.stack([x,y,z],1)),-.03,.03)*.9
        return y
    def _espejo(s,P): Q=P.copy(); Q[:,0]=np.abs(Q[:,0]); return Q
    def prep(s):
        f=s.f; s.liso=s._base; s.poly={}
        o=f["ojo"]; y=float(s.cara_y([o["x"]],[o["z"]])[0]); s.c_ojo=V(o["x"],y-o["sale"]+o["r"],o["z"])
        b=f["boca"]; X=np.linspace(-b["ancho"],b["ancho"],15); Z=b["z"]+b["curva"]*(np.abs(X)/b["ancho"])**2.0; s.boca=np.stack([X,s.cara_y(X,Z)+.004,Z],1)
        n=f["nariz"]; s.punta=V(0,float(s.cara_y([0],[n["z"]])[0])-n["sale"]+n["r"][1],n["z"])
        c=f["ceja"]["pts"]; cx=curva([0,.5,1],[p[0] for p in c]); cz=curva([0,.5,1],[p[1] for p in c]); t=np.linspace(0,1,9); s.ceja=np.stack([cx(t),s.cara_y(cx(t),cz(t)),cz(t)],1); s.ceja_r=curva([0,.4,1],f["ceja"]["r"])(t)
        o=s.f["oreja"]; z=o["z"]; y=o["y"]; xs=np.linspace(.35,0,400); PP=np.stack([xs,np.full(400,y),np.full(400,z)],1).astype(F4); x=float(xs[np.argmax(s._base(PP)<0)])
        a=np.radians(o["abre"]); i=np.radians(o["incl"]); A,B=o["alto"],o["ancho"]
        e2=V(0,np.sin(-i),np.cos(i)); back=V(np.sin(a),np.cos(a)*np.cos(i),0); back=back-e2*float(back@e2); back/=np.linalg.norm(back); w=np.cross(e2,back); w=w*(1 if w[0]>0 else -1)
        c=V(x-.014,y,z)+back*B*.66; s.m_oreja=(c,back,e2,w); s.c_oreja=c
        # pliegue de la sonrisa: de la aleta de la nariz a la comisura
        x0=n["ala"][0]+n["ala"][1]*.75; zz=n["z"]; bx,bz=b["ancho"],b["z"]+b["curva"]
        px=curva([0,.5,1],[x0,bx*.93+.006,bx+.020]); pz=curva([0,.5,1],[zz+.004,(zz+bz)/2+.010,bz-.012]); s.pliegue=np.stack([px(t),s.cara_y(px(t),pz(t)),pz(t)],1)
    def _base(s,P):
        """craneo + mofletes, cuencas y barbilla"""
        f=s.f; Q=s._espejo(P); d=s.craneo(P); o=f["ojo"]; n=f["nariz"]; b=f["boca"]
        def b3(c,r,A): return A*np.exp(-(((Q-V(*c))/V(*r))**2).sum(1))
        yf=float(s.cf(o["z"]))
        d=d-b3((.128,yf+.05,n["z"]+.004),(.062,.09,.052),f["mofletes"])      # mofletes
        d=d+b3((o["x"],yf,o["z"]+.012),(.070,.08,.050),.014)                 # cuencas
        d=d-b3((0,yf-.01,b["z"]+.012),(.085,.08,.050),.010)                  # morro
        d=d-b3((0,float(s.cf(.045)),.045),(.060,.07,.036),f["barbilla"])     # barbilla
        d=d+b3((0,float(s.cf(.09)),b["z"]-.045),(.070,.05,.016),.006)        # bajo el labio
        return d
    def oreja(s,Q):
        """oreja derecha (x>0) en su plano: u hacia delante, v arriba, w hacia fuera"""
        A,B=s.f["oreja"]["alto"],s.f["oreja"]["ancho"]; c,back,e2,w=s.m_oreja; q=Q-c; u=q@back; v=q@e2; k=q@w
        # contorno: redondo arriba, lobulo estrecho abajo
        an=np.linspace(0,2*np.pi,29); U=np.cos(an)*B*(1-.24*paso(-np.sin(an),0,1)); W=np.sin(an)*A; cont=np.stack([U,W],1)
        q2=np.stack([u,v,np.zeros_like(u)],1); C2=np.concatenate([cont,np.zeros((29,1))],1); dc,_=poli(q2,C2); r=np.sqrt((u/B/(1-.24*paso(-v/A,0,1)))**2+(v/A)**2); dentro=np.where(r<1,-dc,dc)
        copa=k-.35*(np.maximum(r,0)**2)*.030                                       # la oreja se curva hacia fuera por el borde
        placa=smax(dentro,np.abs(copa)-.0075,.008)
        # borde (helix): por arriba y por detras, muere en el lobulo
        t=paso(v/A,-.75,-.25)*np.where(u<0,paso(v/A,-.1,.5),1); rr=.0062+.0050*t; borde=np.sqrt(dc**2+(copa-.004)**2)-rr
        lob=elip(np.stack([u,v,k],1),(-.004,-A*.80,.002),(B*.46,A*.26,.0125))
        d=smin(smin(placa,borde,.010),lob,.014)
        # concha y surco
        d=smax(d,-elip(np.stack([u,v,k],1),(-B*.22,-A*.06,.016),(B*.46,A*.44,.017)),.008)
        t1=np.linspace(0,1,9); an2=np.radians(200-240*t1); anti=np.stack([np.cos(an2)*B*.52+B*.02,np.sin(an2)*A*.55+A*.02,np.full(9,.007)],1)
        da,_=poli(np.stack([u,v,k],1),anti); d=smin(d,da-.0052,.010)
        d=smin(d,elip(np.stack([u,v,k],1),(-B*.80,-A*.12,.008),(.010,.017,.010)),.010)       # trago
        return d
    def piel(s,P,orejas=True,cuello=True):
        f=s.f; Q=s._espejo(P); d=s._base(P); o=f["ojo"]; n=f["nariz"]; b=f["boca"]; T=s.punta
        def zona(m,g):
            """aplica g solo a los puntos de la mascara m"""
            if m.any(): d[m]=g(P[m],Q[m],d[m])
        delante=(P[:,1]<-.12)&(P[:,2]>.02)&(P[:,2]<.48)
        def nariz(P,Q,d):
            zp,rp,sp=n["puente"]; yp=float(s.cf(zp)); na=cono(Q,(0,yp+rp*.35,zp),(0,T[1]+.012,T[2]+.016),rp,sp)
            na=smin(na,elip(Q,T,n["r"],rot(-8)),.022); al=elip(Q,(n["ala"][0],T[1]+n["r"][1]*.62,T[2]-.006),(n["ala"][1]*.86,n["ala"][1]*1.15,n["ala"][1]*.86)); na=smin(na,al,.020)
            d=smin(d,na,.026)
            return d
        zona(delante&(Q[:,0]<.16),nariz)
        def boca(P,Q,d):
            e,t=poli(P,s.boca); lab=np.clip(np.sin(np.pi*t),0,1); e2,t2=poli(P,s.boca+V(0,0,-.015)); d=d-b["labio"]*np.exp(-(e2/.0125)**2)*np.clip(np.sin(np.pi*t2),0,1)**.7
            e3,t3=poli(P,s.boca+V(0,0,.012)); d=d-b["labio"]*.45*np.exp(-(e3/.010)**2)*np.clip(np.sin(np.pi*t3),0,1)
            d=d+(.0040+.0020*lab)*np.exp(-(e/.0040)**2)
            com=norma(Q-V(*(s.boca[-1]+V(.006,.002,.002)))); d=d+.005*np.exp(-(com/.014)**2)
            ep,tp=poli(Q,s.pliegue); return d+.0050*np.exp(-(ep/.0085)**2)*np.clip(np.sin(np.pi*np.clip(tp*.86+.10,0,1)),0,1)
        zona(delante&(Q[:,0]<.20)&(Q[:,2]<n["z"]+.06),boca)
        def ceja(P,Q,d): ec,tc=poli(Q,s.ceja); return d-f["ceja"]["sale"]*(1-paso(ec,s.ceja_r.mean()*.35,s.ceja_r.mean()*1.35))
        zona(delante&(Q[:,2]>o["z"])&(Q[:,0]<.22),ceja)
        def ojo(P,Q,d):
            c=s.c_ojo; r=o["r"]; q=Q-c; rr=norma(q); d=smin(d,rr-(r+.0065),.014)
            gz=np.radians(o["cae"]); az=-q[:,0]*np.sin(gz)+q[:,2]*np.cos(gz); ay=-q[:,1]
            su,ii=np.radians([o["sup"],o["inf"]]); ps=az*np.cos(su)-ay*np.sin(su); pi=-(az*np.cos(ii)-ay*np.sin(ii))
            hueco=smax(smax(ps,pi,.010),rr-(r+.014),.006); hueco=smax(hueco,np.abs(q[:,0]*np.cos(gz)+q[:,2]*np.sin(gz))-r*.90,.012); hueco=np.maximum(hueco,-ay+.004); d=smax(d,-hueco,.0045); d=smin(d,rr-(r-.0045),.002)
            ps2=az*np.cos(su+.33)-ay*np.sin(su+.33); return d+.0030*np.exp(-(ps2/.0045)**2-(np.maximum(rr-r-.02,0)/.01)**2)*(ay>0)
        zona(norma(Q-s.c_ojo)<o["r"]+.05,ojo)
        if orejas: zona(norma(Q-s.c_oreja)<f["oreja"]["alto"]*1.9,lambda P,Q,d: smin(d,s.oreja(Q),.016))
        if cuello: zona(P[:,2]<.30,lambda P,Q,d: smin(d,cono(P,(0,-.045,-.30),(0,-.060,.16),.112,.100),.045))
        return d
    def globo(s): return s.c_ojo,s.f["ojo"]["r"]
