# De un punto del cuerpo al pixel del boceto. Sirve igual para color y para relieve
from cabezas import *; import cuerpos as cu, os
AQ=os.path.dirname(os.path.abspath(__file__))+"/o/"
class Muestra:
    """lee un boceto (color 0-1) o su relieve en pixeles con decimales"""
    def __init__(s,rel): s.rel=rel; s.t={}
    def img(s,n):
        if n not in s.t: s.t[n]=np.load(AQ+n+("_rel.npy" if s.rel else "_im.npy"))
        return s.t[n]
    def __call__(s,n,U):
        I=s.img(n); h,w=I.shape[:2]; x=np.clip(U[:,0],0,w-1.01); y=np.clip(U[:,1],0,h-1.01); i=x.astype(int); j=y.astype(int); fx=(x-i).astype(F4); fy=(y-j).astype(F4)
        if I.ndim==3: fx=fx[:,None]; fy=fy[:,None]
        r=(I[j,i]*(1-fx)+I[j,i+1]*fx)*(1-fy)+(I[j+1,i]*(1-fx)+I[j+1,i+1]*fx)*fy; return r if s.rel else (r/255).astype(F4)
    def liso(s,n,c): return np.zeros(n,F4) if s.rel else np.broadcast_to(np.array(c,F4)/255,(n,3)).copy()
    def mezcla(s,a,b,w): return a*w+b*(1-w) if s.rel else a*w[:,None]+b*(1-w[:,None])
def tri(u,L): u=np.mod(u,2*L); return np.where(u>L,2*L-u,u)        # espejo repetido 0..L
def inter(x,T): a,b=zip(*sorted(T)); return np.interp(x,a,b)
class Franja:
    """tira del boceto definida por lineas que la cruzan: (t, x_dentro,y_dentro, x_fuera,y_fuera)"""
    def __init__(s,L): L=np.array(L,float); s.t=L[:,0]; s.L=L[:,1:]
    def __call__(s,t,l):
        q=np.stack([np.interp(t,s.t,s.L[:,i]) for i in range(4)],1); w=np.clip(l*.5+.5,.03,.97)[:,None]; return (q[:,:2]*(1-w)+q[:,2:]*w).astype(F4)
def lado_brazo(P,ro=None):
    """t: 0 hombro, 1 codo, 2 muneca; l: -1 cara interior ... 1 cara exterior, visto de frente"""
    Q=P.copy(); Q[:,0]=np.abs(Q[:,0]); a=[cu.HOMBRO,cu.E_,cu.W_]; T=np.zeros(len(P)); best=np.full(len(P),9.); L=np.zeros(len(P))
    for i in range(2):
        d=a[i+1]-a[i]; n=np.linalg.norm(d); u=d/n; t=(Q-a[i])@u/n; tc=np.clip(t,-.6 if i==0 else 0,1 if i==0 else 1.6); q=Q-a[i]-tc[:,None]*d; r=norma(q); e=V(-u[2],0,u[0]); e/=np.linalg.norm(e); l=q@e; m=r<best-1e-6; best[m]=r[m]; T[m]=(i+tc)[m]; L[m]=l[m]
    return T,L,best
# =====================================================================================================  ROPA Y BRAZOS
def frente_torso(P,filas,y_z,xl,xz,xr):
    """cilindro del torso -> pixel (u,y). devuelve angulo con signo"""
    T=loft_cache(filas); z=P[:,2]; ph=np.arctan2(P[:,0]/T.a(z),-(P[:,1]-T.cy(z))/T.b(z)); y=inter(z,y_z); a,b,c=inter(y,xl),inter(y,xz),inter(y,xr); xc=(a+c)/2; W=(c-a)/2; th=np.arcsin(np.clip((xc-b)/W,-.9,.9)); return ph,y,lambda f: xc+W*np.sin(f-th)
_lc={}
def loft_cache(f):
    k=id(f)
    if k not in _lc: _lc[k]=cu.loft(f)
    return _lc[k]
def U2(x,y): return np.stack([np.broadcast_to(x,np.shape(y)),y],1).astype(F4)
def con_mangas(s,P,N,M,n,torso,manga):
    """torso y mangas son una sola prenda: cada punto se pinta con lo que tenga mas cerca, y la costura se marca"""
    f=s.__dict__.setdefault("_u",{}); 
    if n not in f: c=cu.CUERPOS[n]; f[n]=(cu.sudadera if c["tipo"]=="sudadera" else cu.torso_camiseta)(c["torso"],c["manga"]).U
    dt,dm=f[n](P,True); h=dt-dm+.10*(P[:,2]-1.10)*(P[:,2]>1.10); w=paso(h,-.007,.007); a=torso(P,N,M); b=manga(P,N,M); r=M.mezcla(b*(1.5 if M.rel else 1),a,w); c=np.exp(-(h/.0022)**2)*paso(P[:,2],.90,.98); return r-c*.10 if M.rel else r*(1-.30*c)[:,None]
class Clement:
    dib="cl"
    TY=[(.555,1118),(.655,1066),(.835,911),(1.075,703),(1.20,600),(1.26,560),(1.31,535)]; XL=[(530,590),(560,575),(590,553),(625,525),(660,520),(700,520),(800,527),(900,530),(950,528),(1030,524),(1060,532),(1118,530)]; XZ=[(530,690),(560,675),(600,658),(700,648),(800,643),(900,638),(950,634),(1000,630),(1050,629),(1118,634)]; XR=[(530,845),(560,880),(590,896),(625,880),(660,850),(800,849),(900,857),(1030,862),(1060,855),(1118,852)]
    MAN=Franja([(-.6,842,640,900,612),(-.1,845,672,920,640),(.25,844,740,955,692),(.5,846,800,975,748),(.7,850,845,990,810),(.85,858,882,1002,858),(.98,866,912,1004,896),(1.0,870,928,1003,910),(1.12,884,969,999,954)])
    ANT=Franja([(1.05,888,985,997,970),(1.25,891,1015,994,1010),(1.6,893,1052,990,1048),(1.95,893,1082,985,1080),(2.3,893,1084,985,1082)])
    PAN=Franja([(0,560,1118,533,1118),(.0001,642,1118,533,1118),(.25,690,1215,535,1200),(.40,692,1290,543,1290),(.55,689,1360,553,1360),(.70,690,1430,567,1430),(.82,689,1500,568,1500),(.90,688,1540,564,1540),(1.0,668,1590,560,1572)])
    def torso(s,P,N,M): return con_mangas(s,P,N,M,"Clement",s.tronco,s.manga)
    def tronco(s,P,N,M):
        c=cu.CUERPOS["Clement"]["torso"]; ph,y,f=frente_torso(P,c,s.TY,s.XL,s.XZ,s.XR); g=np.abs(ph); a=M("cl",U2(f(g),y)); b=M("cl_sinlogo",U2(f(g),y)); w=paso(ph,-.12,-.06); r=M.mezcla(a,b,w)
        # espalda: tela lisa y el mismo canale abajo
        u=g*.19/.00118; d=M("cl_sinlogo",U2(664+tri(u,62),np.where(y>1062,y,762+tri(y,125)))); return M.mezcla(r,d,1-paso(g,1.55,1.85))
    def capucha(s,P,N,M):
        ph=np.arctan2(np.abs(P[:,0])/.19,-(P[:,1]+.095)/.165); y=inter(P[:,2],s.TY); a,b,c=inter(y,s.XL),inter(y,s.XZ),inter(y,s.XR); xc=(a+c)/2; W=(c-a)/2; th=np.arcsin(np.clip((xc-b)/W,-.9,.9)); r=M("cl_sinlogo",U2(xc+W*np.sin(ph-th)*.96,y)); u=ph*.2/.00118; d=M("cl_sinlogo",U2(664+tri(u,62),762+tri(P[:,2]/.00118,125))); r=M.mezcla(r,d,(1-paso(ph,1.35,1.75))*paso(ph,.45,.70)*(1-paso(-P[:,2],-1.13,-1.08)))
        dentro=paso(-(N[:,0]*P[:,0]+N[:,1]*(P[:,1]+.095))/np.maximum(np.hypot(P[:,0],P[:,1]+.095),.02),.05,.45)*paso(P[:,2],1.10,1.14); return M.mezcla(M.liso(len(P),(44,41,41)),r,dentro)
    def manga(s,P,N,M): t,l,r=lado_brazo(P); return M("cl",s.MAN(np.where(t<1,t,1+(t-1)*.75),l/.088))
    def interior(s,P,N,M): a=M("cl",U2(656+np.clip(P[:,0],-.040,.040)/.00118,np.clip(inter(P[:,2],s.TY),598,690))); return M.mezcla(a,M.liso(len(P),(222,208,186)),(1-paso(np.abs(P[:,0]),.03,.045))*(P[:,1]<-.12))
    def brazo(s,P,N,M): return antebrazo(s,P,N,M,.060)
    def pantalon(s,P,N,M): return pierna(s,P,N,M,"cl")
class Albert:
    dib="al"
    TY=[(.575,1085),(.62,1040),(.90,800),(1.10,625),(1.215,550),(1.262,505),(1.30,480)]; XL=[(480,548),(700,549),(900,556),(950,552),(1000,542),(1050,534),(1085,536)]; XZ=[(480,722),(550,724),(620,735),(800,735),(950,739),(1085,745)]; XR=[(480,853),(850,853),(950,857),(1000,861),(1050,864),(1085,861)]
    MAN=Franja([(-.6,541,563,512,547),(-.1,538,612,482,574),(.25,536,663,452,628),(.5,534,714,434,676),(.74,531,753,422,722),(.84,530,769,420,738)])
    ANT=Franja([(.6,524,786,432,752),(.85,519,802,429,790),(1.0,506,850,421,848),(1.25,498,905,416,902),(1.55,492,960,414,958),(1.8,485,1005,420,1003),(1.98,482,1046,424,1044),(2.4,482,1048,424,1046)])
    PAN=Franja([(0,738,1087,548,1090),(.10,738,1130,554,1130),(.17,722,1165,562,1165),(.25,700,1202,561,1202),(.31,686,1237,552,1237),(.38,675,1275,542,1275),(.50,658,1345,530,1345),(.62,643,1420,517,1420),(.74,633,1490,514,1490),(.84,622,1548,508,1548),(.89,618,1588,505,1588),(.90,618,1616,503,1612),(1.0,612,1647,505,1645)])
    def torso(s,P,N,M): return con_mangas(s,P,N,M,"Albert",s.tronco,s.manga)
    def tronco(s,P,N,M,nombre="Albert",img="al",liso="al_sinprint"):
        c=cu.CUERPOS[nombre]["torso"]; ph,y,f=frente_torso(P,c,s.TY,s.XL,s.XZ,s.XR); y=np.maximum(y,555-62*np.minimum(np.abs(f(ph)-726)/130,1)**2); th=.19; r=M(img,U2(f(ph),y)) if img==liso else M.mezcla(M(img,U2(f(ph),y)),M(liso,U2(f(-np.abs(ph)),y)),1-paso(np.abs(ph),1.15,1.35))
        g=np.abs(ph); at=np.pi-g; d=M(liso,U2(f(-at),np.where(y<600,600-(600-y)*.2,y))); return M.mezcla(r,d,1-paso(g,1.45,1.70))
    def manga(s,P,N,M): t,l,r=lado_brazo(P); return M("al",s.MAN(t,l/.100))
    def dibujo(s,P,N,M):
        """0 tela, 1 estampado: lo que el color de jugador no tiene que tocar"""
        d=np.abs(s.tronco(P,N,M)-s.tronco(P,N,M,"Albert","al_sinprint")).max(1); return paso(d,.035,.12)*(np.abs(P[:,0])<.20)*(P[:,1]<-.12)*(P[:,2]>.80)*(P[:,2]<1.10)
    def brazo(s,P,N,M): return antebrazo(s,P,N,M,.062)
    def pantalon(s,P,N,M): return pierna(s,P,N,M,"al")
def tine(c,color,media,con=1.,gris=1.):
    """cambia el color de una tela conservando sus luces y pliegues"""
    l=c@V(.30,.59,.11); return np.clip(np.array(color,F4)/255*(np.maximum(l/media,.02)**con)[:,None],0,1).astype(F4)
_es={}
def estampa(M,c,P,N,archivo,x0,x1,z0,z1,opaco=.95,curva=.23,solo_alfa=False):
    """serigrafia en el pecho: sigue la curva del cuerpo"""
    if archivo not in _es:
        import cv2; I=cv2.imread(archivo,cv2.IMREAD_UNCHANGED).astype(F4)/255; I=I if I.shape[2]==4 else np.dstack([I,np.ones(I.shape[:2],F4)]); _es[archivo]=np.dstack([I[:,:,2::-1]*I[:,:,3:],I[:,:,3:]])
    I=_es[archivo]; h,w=I.shape[:2]; s=np.arctan2(P[:,0],-(P[:,1]+.115)+.06)*curva; u=(s-x0)/(x1-x0)*(w-1); v=(z1-P[:,2])/(z1-z0)*(h-1); ok=(u>0)&(u<w-1)&(v>0)&(v<h-1)&(P[:,1]<-.13); i=np.clip(u,0,w-1.01).astype(int); j=np.clip(v,0,h-1.01).astype(int); fx=(np.clip(u,0,w-1.01)-i)[:,None]; fy=(np.clip(v,0,h-1.01)-j)[:,None]
    q=(I[j,i]*(1-fx)+I[j,i+1]*fx)*(1-fy)+(I[j+1,i]*(1-fx)+I[j+1,i+1]*fx)*fy; al=q[:,3]*ok*opaco
    if solo_alfa: return al
    rgb=q[:,:3]/np.maximum(q[:,3:],1e-4); som=np.clip(c.mean(1)/max(1e-3,float(c.mean())),.55,1.25)[:,None]**.6; return c*(1-al[:,None])+rgb*som*al[:,None]
class JoanRamon(Albert):
    CAM=(76,81,87); PIEL=(216,154,114); PAN=Clement.PAN
    def torso(s,P,N,M):
        c=con_mangas(s,P,N,M,"JoanRamon",s.tronco,s.manga)
        return c if M.rel else estampa(M,c,P,N,AQ+"estampa_JoanRamon.png",-.146,.146,.880,1.076)
    def dibujo(s,P,N,M): return estampa(M,np.ones((len(P),3),F4),P,N,AQ+"estampa_JoanRamon.png",-.146,.146,.880,1.076,1.,solo_alfa=True)
    def tronco(s,P,N,M): c=Albert.tronco(s,P,N,M,"JoanRamon","al_sinprint"); return c if M.rel else tine(c,s.CAM,.240)
    def manga(s,P,N,M): t,l,r=lado_brazo(P); c=M("al",s.MAN(t*.84/.78,l/.088)); return c if M.rel else tine(c,s.CAM,.225)
    def brazo(s,P,N,M):
        c=antebrazo(s,P,N,M,.056)
        if M.rel: return c
        c=c*V(*s.PIEL)/V(206,147,113); t,l,r=lado_brazo(P); v=np.clip(ruido(P*V(1,1,.33)*V(1,1,1),300.)*.8+ruido(P*V(1,1,.4),520.,2)*.6-.35,0,1)*paso(t,1.0,1.25)*(1-paso(t,1.85,2.0))*paso(l*np.sign(1.),-.6,.5); return np.clip(c*(1-.30*v[:,None]),0,1).astype(F4)
    def pantalon(s,P,N,M):
        c=pierna(s,P,N,M,"cl")
        if M.rel: return c
        x=np.abs(P[:,0]); f=np.exp(-((x-.125)/.050)**2)*(P[:,1]<-.12)*np.exp(-((P[:,2]-.36)/.13)**2); r=1+.10*ruido(P*V(1,1,.25),420.)+.07*ruido(P*V(.3,.3,1),300.,2); return np.clip(tine(c,(50,51,57),.118,.85)*(1+.75*f)[:,None]*r[:,None],0,1)
class Lisboa(Albert):
    CAM=(33,33,36); PIEL=(236,184,162); PAN=Franja([(t*.89 if t<.89 else t,*q) for t,*q in ()] or [(0,738,1087,540,1090),(.10,738,1130,546,1130),(.18,722,1165,555,1165),(.27,700,1202,554,1202),(.34,690,1237,545,1237),(.42,680,1275,535,1275),(.55,664,1345,523,1345),(.70,650,1420,510,1420),(.84,640,1490,507,1490),(.95,630,1548,501,1548),(1.0,628,1578,499,1578)])
    def torso(s,P,N,M):
        c=con_mangas(s,P,N,M,"Lisboa",s.tronco,s.manga)
        return c if M.rel else estampa(M,c,P,N,s.EST,-.056,.056,.845,1.005,1.)
    EST=os.path.dirname(os.path.abspath(__file__))+"/../../Personajes/estampas/Lisboa.png"
    def tronco(s,P,N,M): c=Albert.tronco(s,P,N,M,"Lisboa","al_sinprint"); return c if M.rel else tine(c,s.CAM,.240,1.15)
    def manga(s,P,N,M): t,l,r=lado_brazo(P); c=M("al",s.MAN(t*.84,l/.112)); return c if M.rel else tine(c,s.CAM,.225,1.15)
    def larga(s,P,N,M):
        t,l,r=lado_brazo(P); c=M("cl",Clement.MAN(np.interp(t,[.6,1.0,1.82,1.86,2.02],[.25,.62,.98,1.0,1.12]),l/.070)); return c if M.rel else tine(c,(37,50,78),.33,.8)
    def brazo(s,P,N,M): c=antebrazo(s,P,N,M,.055); return c if M.rel else np.clip(c*V(*s.PIEL)/V(206,147,113),0,1)
    def pantalon(s,P,N,M):
        c=pierna(s,P,N,M,"al")
        if M.rel: return c
        x=np.abs(P[:,0]); r=1+.09*ruido(P*V(1,1,.25),420.)+.06*ruido(P*V(.3,.3,1),300.,2); c=tine(c,(43,43,47),.31,.9)*r[:,None]; z=P[:,2]                      # pespuntes claros de vaquero de trabajo
        for d in(np.abs(z-.300-.10*np.maximum(x-.13,0))+(P[:,1]>-.10)*9,np.abs(x-.232-.05*(.3-z))+((z>.50)|(z<.12))*9+(np.abs(P[:,1]+.10)>.12)*9): c=c+(np.exp(-(d/.0014)**2)*(np.sin((x+z+P[:,1])*1000)>-.2)*.16)[:,None]
        return np.clip(c,0,1)
class Raul(Albert):
    CAM=(47,48,51); PIEL=(226,168,138); _t=Albert.PAN.t; PAN=Franja(np.column_stack([np.where(_t<=.891,_t*.835/.89,.8351+(_t-.90)/.10*.1649),Albert.PAN.L]))
    EST=AQ+"estampa_Raul.png"; REC=(-.142,.142,.862,1.066)
    def torso(s,P,N,M):
        c=con_mangas(s,P,N,M,"Raul",s.tronco,s.manga); return c if M.rel else estampa(M,c,P,N,s.EST,*s.REC,1.)
    def dibujo(s,P,N,M): return estampa(M,np.ones((len(P),3),F4),P,N,s.EST,*s.REC,1.,solo_alfa=True)
    def tronco(s,P,N,M):
        c=Albert.tronco(s,P,N,M,"Raul","al_sinprint"); z=P[:,2]
        if M.rel: return c
        an=np.arctan2(P[:,0]/1.15,-(P[:,1]+.118)); can=1-paso(z,.645,.651); c=tine(c,s.CAM,.240,.95)*(1-.30*can*(.5+.5*np.sin(an*158)))[:,None]
        sd=cu.poligono(P[:,0],z,cu.BOLSILLO); f=(P[:,1]<-.12)*paso(z,.650,.660); c=c*(1-(.45*np.exp(-((sd-.0012)/.0022)**2)*f))[:,None]*(1+.10*np.exp(-((sd+.0070)/.0040)**2)*f)[:,None]
        for q in(.0125,.0175): c=c+(np.exp(-((sd+q)/.0011)**2)*f*(np.sin((P[:,0]+z*1.3)*850)>-.25)*.055)[:,None]
        return np.clip(c,0,1)
    def manga(s,P,N,M): t,l,r=lado_brazo(P); c=M("cl",Clement.MAN(np.where(t<1,t,1+(t-1)*.63),l/.096)); return c if M.rel else tine(c,s.CAM,.33,.9)
    def capucha(s,P,N,M):
        x=np.abs(P[:,0]); ph=np.arctan2(x/.19,-(P[:,1]+.095)/.165); c=tine(M("cl_sinlogo",U2(664+tri(ph*.2/.00118,62),762+tri(P[:,2]/.00118,125))),s.CAM,.33,.9); w=cu.tabla([1.0,1.098,1.112,1.145,1.19,1.24,1.30,1.39],[0,.0,.006,.036,.078,.112,.138,.160])(P[:,2]); e=x-w; f=(P[:,1]<-.10)*paso(P[:,2],1.088,1.104)
        for q in(.0165,.0235): c=c+(np.exp(-((e-q)/.0012)**2)*f*(np.sin((P[:,2]+x)*900)>-.25)*.055)[:,None]
        dentro=paso(-(N[:,0]*P[:,0]+N[:,1]*(P[:,1]+.095))/np.maximum(np.hypot(P[:,0],P[:,1]+.095),.02),.05,.45)*paso(P[:,2],1.13,1.17); costura=np.exp(-(x/.0022)**2)*(P[:,1]>0); return np.clip(c*(1-.45*dentro)[:,None]*(1-.35*costura)[:,None],0,1)
    def brazo(s,P,N,M):
        c=antebrazo(s,P,N,M,.061)
        if M.rel: return c
        t,l,r=lado_brazo(P); v=np.clip(ruido(P*V(1,1,.33),300.)*.8+ruido(P*V(1,1,.4),520.,2)*.6-.40,0,1)*paso(t,1.0,1.2)*(1-paso(t,1.75,1.95)); return np.clip(c*V(*s.PIEL)/V(206,147,113)*(1-v[:,None]*V(.16,.22,.26)),0,1).astype(F4)
    def guante(s,P,N,M):
        """cuero negro mate con poros, costuras claras y correa lisa"""
        h=(P*V(1,1,1)-0); Q=np.abs(P*V(1,0,0))+P*V(0,1,1); u=(cu.W_-cu.E_)/np.linalg.norm(cu.W_-cu.E_); h=(Q-cu.W_)@u; co=paso(-h,.012,.018); por=np.sin(P[:,1]*1250+P[:,2]*500)*np.sin(P[:,2]*1250-P[:,1]*500); r=1+.07*ruido(P,70.)+.06*ruido(P,210.,2)-.13*(por>.45)*(1-co); c=np.array((50,51,55),F4)/255*(1-co)[:,None]+np.array((66,67,72),F4)/255*co[:,None]; c=c*r[:,None]
        e=np.sqrt(np.sqrt(((Q[:,1]+.146)/.0385)**4+((Q[:,2]-.646)/.0275)**4))-1; e=np.where(Q[:,0]>.40,e*.022,9.); li=[np.abs(e-.0095),np.abs(np.abs(h+.050)-.0300)]
        for p,rr in list(cu.DEDOS.values()): k=p[0]+(p[1]-p[0])*.60; w=(p[1]-p[0])/np.linalg.norm(p[1]-p[0]); li.append(np.abs((Q-k)@w+.0095)+(np.linalg.norm(Q-k,axis=1)>rr*1.9)*9)
        for d in li: c=c+(np.exp(-(d/.0010)**2)*(np.sin((P[:,1]+P[:,2])*950)>-.2)*.10)[:,None]
        return np.clip(c,0,1).astype(F4)
    def panuelo(s,P,N,M):
        if "_pan" not in s.__dict__: import cv2; s._pan=cv2.imread(AQ+"panuelo_Raul.png")[:,:,::-1].astype(F4)/255
        an=np.arctan2(P[:,0],-(P[:,1]+.098)); I=s._pan; h,w=I.shape[:2]; x=np.clip(tri(an*.158*2000+120,w-2),0,w-2); y=np.clip(tri((1.45-P[:,2]-.055*np.cos(an))*2000,h-2),0,h-2); i=x.astype(int); j=y.astype(int); fx=(x-i)[:,None]; fy=(y-j)[:,None]; c=(I[j,i]*(1-fx)+I[j,i+1]*fx)*(1-fy)+(I[j+1,i]*(1-fx)+I[j+1,i+1]*fx)*fy
        r=1+.05*ruido(P,60.)+.04*np.sin((P[:,2]+P[:,0])*2600)*np.sin((P[:,2]-P[:,0])*2600); return np.clip(c*r[:,None],0,1).astype(F4)
    def pantalon(s,P,N,M):
        """vaquero azul gastado en las rodillas, con pespuntes ocres y la vuelta del bajo por el reves, mas clara"""
        c=pierna(s,P,N,M,"al")
        if M.rel: return c
        x=np.abs(P[:,0]); y,z=P[:,1],P[:,2]; k1,k2=V(.134,-.116,.315),V(.152,-.088,s.cp["bajo"]); u_=(k2-k1)/np.linalg.norm(k2-k1); Q_=np.abs(P*V(1,0,0))+P*V(0,1,1); h_=(Q_-k2)@u_; bajo=paso(h_,-s.cp["vuelta"]-.0045,-s.cp["vuelta"]-.0010); sar=np.sin((P[:,0]+z*1.0+y)*2300); r=1+.10*ruido(P*V(1,1,.22),430.)+.07*ruido(P*V(.3,.3,1),310.,2)+.035*sar; a=tine(c,(62,96,144),.31,.95); b=tine(c,(140,160,190),.31,.45)
        ga=.55*np.exp(-((x-.140)/.050)**2-((z-.330)/.070)**2)*(y<-.13)+.22*np.exp(-((x-.125)/.055)**2-((z-.430)/.060)**2)*(y<-.13)+.20*np.exp(-((x-.10)/.060)**2-((z-.44)/.055)**2)*(y>-.02); ga=np.clip(ga*(1+.45*ruido(P*V(1,1,.3),160.)),0,1)[:,None]; a=a*(1-ga)+np.array((168,186,208),F4)/255*ga*np.clip(c.mean(1)/.31,.7,1.2)[:,None]; c=a*(1-bajo[:,None])+b*bajo[:,None]; c=c*r[:,None]
        oc=np.array((196,150,92),F4)/255; no=(1-bajo); g=(np.sin((x+z+y)*820)>-.25)
        bp=cu.poligono(x,z,[(.040,.545),(.148,.545),(.146,.440),(.095,.412),(.044,.436)]); bo=np.abs(np.sqrt(((x-.215)/.105)**2+((z-.605)/.095)**2)-1)*.095
        c=c*(1-.40*np.exp(-(np.abs(bp)/.0020)**2)*(y>-.06)*no)[:,None]*(1-.40*np.exp(-(np.abs(bo)/.0022)**2)*(y<-.13)*no)[:,None]*(1-.40*np.exp(-(x/.0022)**2)*(z>.44)*no)[:,None]*(1-.35*np.exp(-((y+.108+(.45-z)*.02)/.0022)**2)*(x>.12)*no)[:,None]
        for d in(np.abs(np.abs(bp+.0045)-.0025)+(y<-.06)*9,np.abs(np.abs(bo-.0060)-.0026)+((y>-.13)|(x>.21)|(z<.50))*9,np.abs(np.where(z>.500,P[:,0]-.024,np.hypot(P[:,0]-.0,z-.500)-.024))+((y>-.13)|(P[:,0]<0)|(z<.476))*9,np.abs(y+.101+(.45-z)*.02)+(x<.12)*9,np.abs(h_+.013)): c=c*(1-(np.exp(-(d/.0012)**2)*g*(.80*no+.25*bajo))[:,None])+oc*(np.exp(-(d/.0012)**2)*g*(.80*no+.25*bajo))[:,None]
        return np.clip(c,0,1).astype(F4)
def antebrazo(s,P,N,M,r0):
    t,l,r=lado_brazo(P); w=np.interp(t,[0,1,1.35,2.0,2.4],[r0*1.12,r0,r0*1.03,.046,.046]); a=M(s.dib,s.ANT(t,l/w)); b=mano_piel(s,P,N,M); return M.mezcla(a,b,1-paso(P[:,2]*-1,-.80,-.725))
def mano_piel(s,P,N,M):
    n=len(P)
    if M.rel: return np.zeros(n,F4)
    c=Muestra.__call__(M,s.dib,s.ANT(np.full(400,1.9),np.linspace(-.6,.6,400))).mean(0)*1.03; Q=P.copy(); Q[:,0]=np.abs(Q[:,0]); R=np.zeros(n,F4); som=np.zeros(n,F4); una=np.zeros(n,F4)
    for k,(p,r) in list(cu.DEDOS.items())+[("P",(cu.PULGAR,.0245))]:
        d0=norma(Q-p[1 if k=="P" else 0])-r; R=np.maximum(R,.75*np.exp(-(np.maximum(d0,0)/.012)**2)*(N[:,0]*np.sign(P[:,0])>-.1)); d3=norma(Q-p[3]); R=np.maximum(R,np.exp(-(d3/.030)**2)*.9)
        for j in(1,2):
            u=(p[j+1]-p[j-1]); u=u/np.linalg.norm(u); h=(Q-p[j])@u; q=norma(Q-p[j]-h[:,None]*u); som=np.maximum(som,np.exp(-(h/.0016)**2)*(q<r*1.35)*.35); R=np.maximum(R,.45*np.exp(-(h/.010)**2)*(q<r*1.3))
        # una: por fuera de la yema
        u=(p[3]-p[2])/np.linalg.norm(p[3]-p[2]); fu=V(1,0,0) if k!="P" else V(.25,-.95,.1); fu=fu-u*(fu@u); fu/=np.linalg.norm(fu); la=np.cross(u,fu); q=Q-(p[3]+u*r*.10); e=np.sqrt(np.abs((q@la)/(r*.62))**2.6+np.abs((q@u)/(r*.74))**2.6+1e-9); ok=((q@fu)>r*.25)&(norma(q)<r*2); una=np.maximum(una,np.where(ok,1-paso(e,.86,.98),0)); som=np.maximum(som,np.where(ok,np.exp(-((e-1.02)/.10)**2)*.42,0))
    col=np.broadcast_to(c,(n,3))*(1+.05*ruido(P,18.)[:,None]*V(1,1,1)); col=col*(1-R[:,None]*V(.02,.14,.17)); col=col*(1-som[:,None]*V(.55,.75,.8)); col=col*(1-una[:,None])+(c*V(1.06,1.05,1.07)+V(.03,.02,.03))*una[:,None]; return np.clip(col,0,1).astype(F4)
def pierna(s,P,N,M,img):
    """t: 0 cintura, .25 entrepierna, 1 bajo; l: -1 costura de dentro, 1 costura de fuera"""
    c=s.cp; K=[V(.112,-.115,.475),V(.134,-.116,.315),V(.152,-.088,c.get("bajo",.105))]; z=P[:,2]; x=np.abs(P[:,0]); t=np.interp(-z,[-.62,-.455,-K[2][2]],[0,.25,1]); cx=np.interp(-z,[-.475,-.315,-K[2][2]],[.112,.134,.152]); r=np.interp(-z,[-.475,-.315,-K[2][2]],[c["mus"],c["rod"],c["baj"]+(.010 if c.get("vuelta") else 0)]); l1=np.clip((x-cx)/r,-1,1); l0=np.clip(np.arcsin(np.clip(x/(c["cad"]*1.0),0,1))/(np.pi/2)*2-1,-1,1)
    w=paso(z,.44,.53); l=l0*w+l1*(1-w); return M(img,s.PAN(t,l))
# =====================================================================================================  CARA
class Cara:
    """piel de la cabeza proyectando el boceto; lo que no se ve se toma del otro lado, y la nuca se rellena"""
    def __init__(s,nombre,C):
        import dibujo; s.n=nombre; s.C=C; s.D=dibujo.Dibujo(nombre,C); x=s.D.x; R=rot(ey=x[2])@rot(ex=x[1])@rot(ez=-x[0]); s.ojo=-(R.T@V(0,1,0)); s.lado=1 if s.D.x[0]>0 else -1; s.mez=(-.045,-.004) if nombre=="Clement" else (-.125,-.065); s.im={"Clement":"cl_cara","Albert":"al_cara"}[nombre]; s.val=np.load(AQ+s.im[:2]+"_val.npy")
    def _lee(s,P,N,M):
        U,_=s.D.px(P); h,w=s.val.shape; v=s.val[np.clip(U[:,1].round().astype(int),0,h-1),np.clip(U[:,0].round().astype(int),0,w-1)]; Ns=trozos(lambda q:grad(s.C._base,q,.004),P); Ns=Ns/np.maximum(norma(Ns),1e-6)[:,None]; return M(s.im,U),paso(np.maximum(N@s.ojo,Ns@s.ojo*(1-paso(-s.C.oreja(np.abs(P*V(1,0,0))+P*V(0,1,1)),-.014,-.008))),.26,.62)*v
    def __call__(s,P,N,M,fondo):
        """P,N en coordenadas de la cabeza; fondo: color (o relieve) donde el dibujo no llega"""
        E=V(-1,1,1); a,wa=s._lee(P,N,M); b,wb=s._lee(P*E,N*E,M); x=P[:,0]*s.lado; al=paso(x,*s.mez); c=M.mezcla(a,b,al); w=np.where(x>sum(s.mez)/2,wa,wb)*paso(P[:,2],-.030,.004); return M.mezcla(c,fondo,paso(w,.30,.85))
def pelo_rapado(P,M,img="cl_cara"):
    """cabeza rapada: muestra del rapado del dibujo repetida alrededor"""
    Q=P-V(0,-.03,.30); r=np.maximum(norma(Q),.05); an=np.arctan2(Q[:,0],Q[:,1]); f=ruido(np.stack([an*r*620,Q[:,2]*130,r*60],1),1.)*.6+ruido(np.stack([an*r*1100,Q[:,2]*240,r*90],1),1.,3)*.5+.35*ruido(P,22.,5); f=np.clip(.5+.42*f,0,1)[:,None]; return ((1-f)*V(.36,.275,.225)+f*V(.60,.47,.38)).astype(F4)
