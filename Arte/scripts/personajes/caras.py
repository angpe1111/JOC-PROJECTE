# Pintura de caras, ojos, zapatos y accesorios
import cv2; from pintura import *
K=lambda *c: np.array(c,F4)/255
def une(a,b,w): return a*(1-w[:,None])+b*w[:,None]
_ca={}
OJOS=dict(Clement=((96,58,32),(52,28,15)),Albert=((112,66,34),(60,32,16)),JoanRamon=((92,56,32),(48,27,15)),Lisboa=((120,136,144),(66,82,94)),Raul=((112,86,52),(54,38,23)))
def ojo(n,p,q,C):
    c,r=C.globo(); s=np.sign(p[:,0]); d=(p-c*np.stack([s,np.ones_like(s),np.ones_like(s)],1))/r; mira=V(0,-1,.0); cl,os_=[K(*x) for x in OJOS[n]]
    x=d[:,0]; z=d[:,2]; f=-d[:,1]; ang=np.where(f>0,np.sqrt(x*x+z*z),1.2); an=np.arctan2(z,x); I=.53; pu=.325                       # iris y pupila (en radios del globo)
    col=np.broadcast_to(K(247,245,242),(len(p),3))*(1-.10*paso(ang,.55,1.0))[:,None]; col=col*(1-(paso(z,.18,.62)*.30)[:,None]*K(200,190,180)); col=une(col,K(232,190,175),paso(-s*x,.72,.98)*.45)
    ra=.5+.5*np.sin(an*31+2.3*np.sin(an*7)); iris=cl*(1-.0)+0*ang[:,None]; k=paso(ang,pu,I); iris=une(np.broadcast_to(os_,(len(p),3)),np.broadcast_to(cl*1.18,(len(p),3)),np.clip(.25+.75*np.sin(np.clip(k,0,1)*np.pi*.75)+.18*(ra-.5),0,1)); iris=iris*(1+.35*paso(-z,.05,.40))[:,None]*(1-.35*paso(z,.05,.42))[:,None]
    iris=une(iris,K(26,15,10)*np.ones((len(p),3),F4),paso(ang,I*.86,I*1.0)*.85); col=une(col,iris,1-paso(ang,I-.012,I+.014)); col=une(col,np.broadcast_to(K(10,7,6),(len(p),3)),1-paso(ang,pu-.014,pu+.014))
    b=np.sqrt((x-.155)**2+(z-.185)**2); col=une(col,np.ones((len(p),3),F4),1-paso(b,.085,.110)); b=np.sqrt((x+.17)**2+(z+.20)**2); col=une(col,np.ones((len(p),3),F4),(1-paso(b,.03,.075))*.35); return col.astype(F4)
def parpado(n,p,q,C,c,fino=1.):
    """raya de pestanas en el borde del parpado y piel algo mas rojiza en el borde de abajo"""
    o=C.f["ojo"]; cc,r=C.globo(); Q=p.copy(); s=np.sign(p[:,0]); Q[:,0]=np.abs(Q[:,0]); d=Q-cc; rr=norma(d); su,ii=np.radians([o["sup"],o["inf"]]); ay=-d[:,1]; ps=d[:,2]*np.cos(su)-ay*np.sin(su); pi_=-(d[:,2]*np.cos(ii)-ay*np.sin(ii)); cerca=(1-paso(rr,r+.012,r+.020))*(ay>0)
    w=cerca*(1-paso(ps,.0045*fino,.0085*fino))*(ps>-.012)*(d[:,2]>-.004); c=une(c,np.broadcast_to(K(44,24,18),c.shape),np.clip(w,0,1)*.93)
    w=cerca*(1-paso(pi_,.001,.006))*(pi_>-.012)*(d[:,2]<.004); return une(c,np.broadcast_to(K(170,95,75),c.shape),np.clip(w,0,1)*.55)
def piel_base(n,p,q,C,col):
    """piel lisa pintada: mas roja en nariz, mejillas y orejas"""
    T=C.punta; Q=p.copy(); Q[:,0]=np.abs(Q[:,0]); f=C.f; roj=.85*np.exp(-(norma((Q-T)/V(1,1,1))/.062)**2)+.60*np.exp(-(((Q[:,0]-.135)/.055)**2+((Q[:,2]-T[2]-.015)/.045)**2))*(q[:,1]<.2); roj=roj+.75*paso(-norma(Q-C.c_oreja),-.105,-.07); roj=np.clip(roj+.25*paso(ruido(p,9.),.0,1.),0,1)
    luz=.10*paso(p[:,2],.32,.50)-.06*paso(-p[:,2],-.14,.02); c=col[None]*(1+luz)[:,None]*(1+.018*ruido(p,60.)[:,None]+.02*ruido(p,14.,3)[:,None]); return c*(1-roj[:,None]*K(8,46,50))
import pelo,pelo_raul
def pinta(n,b,p,q,C,M,ao):
    if b=="ojo": return ojo(n,p,q,C)
    if n in("Clement","Albert"):
        if n not in _ca: _ca[n]=Cara(n,C)
        piel=dict(Clement=K(226,160,126),Albert=K(226,156,122))[n]; base=piel_base(n,p,q,C,piel)
        if n=="Clement":
            r=pelo_rapado(p,M); a_,b_,_=esfer(p); h=dentro2(a_,b_,BORDE[n])+.8*ruido(p,60.)+2.4*ruido(p*V(1,1,.35),420.); no=C.oreja(np.abs(p*V(1,0,0))+p*V(0,1,1)); no=paso(no,.004,.012); base=une(base,r,paso(h,-4.,5.)*no)
            bar=paso(b_+3*ruido(p,30.),97,124)*paso(a_,36,56)*(1-paso(a_,92,104))*no; bar=np.maximum(bar,paso(-p[:,2],-.05,.0)*paso(-p[:,1],.10,.16)*(1-paso(-p[:,2],.02,.05))); gr=np.clip(.5+.9*ruido(p*V(1,1,.45),620.),0,1); base=une(base,np.broadcast_to(K(118,88,70),base.shape),bar*(.30+.50*gr))
        else: base=une(base,np.broadcast_to(K(52,40,34),base.shape),paso(dentro2(*esfer(p)[:2],BORDE[n]),-3.,3.)*paso(C.oreja(np.abs(p*V(1,0,0))+p*V(0,1,1)),.004,.012))
        if n=="Albert": import barba; base=barba.fondo(p,q,base,_ca[n])
        c=_ca[n](p,q,M,base.astype(F4))
    else: import caras2; c=caras2.cara(n,p,q,C,M,ao)
    return parpado(n,p,q,C,c)
ZAP=dict(Clement=dict(cuerpo=(190,180,166),punta=(150,140,128),suela=(222,214,200),talon=(168,96,54),canto=(196,186,170),cordon=(214,206,192),dentro=(120,110,100)),
 Albert=dict(cuerpo=(30,72,70),punta=(44,48,50),suela=(226,218,204),talon=(44,48,50),canto=(168,118,66),cordon=(224,214,194),dentro=(60,62,62)),
 JoanRamon=dict(cuerpo=(38,39,42),punta=(56,57,61),lado=(222,220,214),suela=(236,233,226),talon=(222,220,214),canto=(30,30,32),cordon=(28,28,30),dentro=(50,50,52)),
 Raul=dict(cuerpo=(47,48,51),punta=(39,40,43),suela=(104,103,100),talon=(39,40,43),canto=(80,79,77),cordon=(84,85,87),dentro=(46,46,48)),
 Lisboa=dict(cuerpo=(36,36,40),punta=(28,28,31),suela=(236,226,222),talon=(28,28,31),canto=(226,206,200),cordon=(40,40,44),dentro=(40,40,42)))
def zapato(n,b,p,q,ao):
    z=ZAP[n]; N_=len(p)
    if b=="cordones": t=ruido(p,420.); return np.clip(np.broadcast_to(K(*z["cordon"]),(N_,3))*(1+.10*t[:,None]),0,1)
    pie=cu.Pie(**cu.CUERPOS[n]["pie"]); Q=p.copy(); Q[:,0]=np.abs(Q[:,0]); l=pie.loc(Q); u,v,h=l[:,0],l[:,1],l[:,2]; L=pie.L; su=pie.su; c=np.broadcast_to(K(*z["cuerpo"]),(N_,3)).copy(); gr=1+.035*ruido(p,170.)+.03*ruido(p,45.,2)
    top=.075*pie.e; w_p=paso(u,L*.72-.0025,L*.72+.0025)*(1-paso(h,top-.002,top+.002)); lado=paso(np.abs(v),.026*pie.an,.029*pie.an)*paso(u,L*.40-.002,L*.40+.002)*(1-paso(u,L*.68,L*.70))*paso(h,su+.02,su+.03); tal=1-paso(u,L*.20-.0025,L*.20+.0025)
    c=une(c,np.broadcast_to(K(*z["punta"]),c.shape),w_p); c=une(c,np.broadcast_to(K(*z.get("lado",z["punta"])),c.shape),lado); c=une(c,np.broadcast_to(K(*z["talon"]),c.shape),tal*(1 if n!="Clement" else paso(h,.075,.079)))
    if n=="Clement": c=une(c,np.broadcast_to(K(150,140,128),c.shape),tal*(1-paso(h,.075,.079)))
    # pespuntes
    for d in(np.abs(u-L*.72+.006)+(h>top)*9,np.abs(u-L*.20-.006),np.abs(np.abs(v)-.0305*pie.an)+((u<L*.40)|(u>L*.70)|(h<su+.03))*9): c=c*(1-.28*np.exp(-(d/.0013)**2)*(np.sin((u+v+h)*900)>-.3))[:,None]
    c=c*gr[:,None]; s=1-paso(h,su-.001,su+.002); cs=np.broadcast_to(K(*z["suela"]),c.shape)*(1-.25*np.exp(-((h-su*.62)/.0022)**2))[:,None]; cs=une(cs,np.broadcast_to(K(*z["canto"]),c.shape),1-paso(h,su*.30,su*.34)); c=une(c,cs,s); de=elip(l,(L*.21,0,.175*pie.e),(.069,.046*pie.an+.007,.062*pie.e+.003)); c=une(c,np.broadcast_to(K(*z["dentro"]),c.shape),1-paso(de,-.004,.002)); return np.clip(c,0,1)
def tinte(n,b,c,p,q): return c
def extra_pelo(n,p,q,C,M,ao):
    import pelo; return pelo.color(AT,q,p,pelo.PALETA[n],1.,{"JoanRamon":.5,"Lisboa":.62}.get(n,1.),*(((.05,.26),.24) if n=="Raul" else ())).astype(F4)
def extra_coleta(n,p,q,C,M,ao): import pelo; return pelo.color(AT,q,p,pelo.PALETA[n+".coleta"],1.,1.,(.10,.36),.34).astype(F4)
def extra_goma(n,p,q,C,M,ao): return (np.broadcast_to(K(30,30,33),(len(p),3))*(1+.16*np.sin(ruido(p,40.)*6+p[:,0]*700)+.10*ruido(p,160.))[:,None]).astype(F4)
def extra_cordon(n,p,q,C,M,ao): return (np.broadcast_to(K(37,38,41),(len(p),3))*(1+.20*np.sin(p[:,2]*1500+np.sign(q[:,0])*1.5)*(np.abs(q[:,2])<.75))[:,None]).astype(F4)
def extra_ojal(n,p,q,C,M,ao): return np.clip(np.broadcast_to(K(116,118,124),(len(p),3))*(.75+.55*paso(q[:,2]-.3*q[:,1],-.5,.9))[:,None],0,1).astype(F4)
def extra_gafas(n,p,q,C,M,ao): return np.broadcast_to(K(46,60,116),(len(p),3))*(1+.25*paso(q[:,2],.2,.9))[:,None]
def extra_aro(n,p,q,C,M,ao):
    c=K(176,178,184) if n=="Clement" else K(30,30,33); return np.broadcast_to(c,(len(p),3))*(.75+.45*paso(q[:,2]-.4*q[:,1],-.6,.9))[:,None]
def extra_cinta(n,p,q,C,M,ao): return np.broadcast_to(K(28,84,196),(len(p),3))*(1+.05*np.sin(p[:,2]*1400))[:,None]
def extra_auricular(n,p,q,C,M,ao): return np.broadcast_to(K(34,34,37),(len(p),3))*(.80+.55*paso(q[:,2]*.7-q[:,1]*.4,-.2,.95))[:,None]
def extra_reloj(n,p,q,C,M,ao):
    from caras_reloj import ejes; c0,u,o,v=ejes(); h=(p-c0)@u; r=norma(p-c0-h[:,None]*u); c=np.broadcast_to(K(30,30,33),(len(p),3))*(1+.35*(np.sin(h*1500)>.6)*(r<.056))[:,None]; k=(p-c0)@o; w=norma(p-c0-k[:,None]*o); es=(k>.0575)&(w<.0205); c=np.where(es[:,None],K(16,22,34),c); c=np.where(((k>.0575)&(w>=.0205))[:,None],K(88,90,96),c)
    m=es&(np.abs(w-.0140)<.0016); c=np.where(m[:,None],K(70,200,150),c); return c.astype(F4)
