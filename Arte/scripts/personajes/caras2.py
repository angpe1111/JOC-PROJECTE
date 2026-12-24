# Caras pintadas a mano (sin boceto): Joan Ramon y Artem. Piel, sombras, arrugas, labios, cejas y sombra de barba
from caras import *; from cabezas import esfer,dentro2,BORDE
PIEL=dict(Raul=K(238,184,156),JoanRamon=K(225,163,124),Lisboa=K(239,190,167))
def raya(Q,L,a,punta=True):
    """linea pintada suave a lo largo de una polilinea; a: ancho"""
    e,t=poli(Q,L); return np.exp(-(e/a)**2)*(np.clip(np.sin(np.pi*np.clip(t,0,1)),0,1)**.6 if punta else 1)
def pon_y(C,L):
    L=np.array(L,F4); return np.stack([L[:,0],C.cara_y(L[:,0],L[:,1],lambda P: C.piel(P,False,False)),L[:,1]],1).astype(F4)
def suma(c,col,w): return c*(1-w[:,None])+np.broadcast_to(col,c.shape)*w[:,None]
def cejas(n,C,p,Q,c):
    f=C.f["ceja"]; L=C.ceja; e,t=poli(Q,L); zc=np.interp(Q[:,0],L[:,0],L[:,2]); v=Q[:,2]-zc; r=np.interp(t,np.linspace(0,1,len(C.ceja_r)),C.ceja_r); s=t*.13; inc=np.interp(t,[0,.25,1],[1.5,.55,-.15])               # los pelos salen hacia arriba y se tumban hacia fuera
    a=ruido(np.stack([(v-inc*s)*520,s*46,Q[:,0]*0],1).astype(F4),1.)*.6+ruido(np.stack([(v-inc*s)*980,s*80,Q[:,0]*0],1).astype(F4),1.,3)*.5; w=(1-paso(e/r+.24*a,.82,1.22))*(Q[:,1]<-.1); dens=np.interp(t,[0,.12,.8,1],[.55,1,1,.6]); osc,cla=dict(JoanRamon=(K(30,23,21),K(86,68,60)),Lisboa=(K(47,33,27),K(98,72,58)),Raul=(K(56,41,34),K(118,92,76)))[n]
    col=osc+(cla-osc)*np.clip(.30+.75*a+.25*paso(v,.0,.012),0,1)[:,None]; w=w*np.clip(dens+.35*a,0,1)*(.90 if n=="Lisboa" else .97); return c*(1-w[:,None])+col*w[:,None]
def cara(n,p,q,C,M,ao):
    N=len(p); Q=p.copy(); Q[:,0]=np.abs(Q[:,0]); qs=q.copy(); qs[:,0]=np.abs(q[:,0]); f=C.f; T=C.punta; cj,rj=C.globo(); jr=n=="JoanRamon"; ra=n=="Raul"; delante=paso(-p[:,1],.02,.16); x,z=Q[:,0],p[:,2]; b=C.boca[-1]; ore=C.oreja(Q); no=paso(ore,.003,.010); g=lambda c_,r_: np.exp(-(((Q-V(*c_))/V(*r_))**2).sum(1))
    # tono de piel: manchas suaves y luz de pintor (arriba-izquierda), sombra calida
    c=PIEL[n]*(1+.030*ruido(p,11.)+.022*ruido(p,34.,2)+.018*ruido(p,110.,3)+.020*ruido(p,330.,4))[:,None]
    luz=q@(V(-.28,-.70,.62)/norma(V(-.28,-.70,.62))); so=1-paso(luz,-.35,.80); c=c*(1-so[:,None]*V(.15,.27,.31))*(1+.085*paso(luz,.62,.98))[:,None]
    # zonas de color: frente amarilla, medio rojo, mandibula fria
    c=c*(1+paso(z,.34,.44)[:,None]*V(.015,.012,-.03)); roj=.80*g(T+V(0,.0,.0),(.055,.075,.050))+.62*g((.128,T[1]+.08,T[2]+.004),(.052,.12,.044))+.35*g((0,T[1]+.05,.045),(.06,.08,.035))+.80*(1-paso(ore,.0,.020))+.35*g((cj[0]+.020,cj[1]-.03,cj[2]-.052),(.04,.06,.012))
    c=c*(1-np.clip(roj,0,1.1)[:,None]*(V(.035,.185,.200) if jr else V(.03,.215,.205) if ra else V(.02,.175,.150)))
    # cuencas, parpado de arriba, ojeras
    d=norma(Q-cj); az=(Q-cj)[:,2]; ar=np.exp(-((d-rj-.010)/.016)**2)*delante; c=c*(1-(ar*(.30+.35*paso(az,-.005,.03)))[:,None]*(V(.55,.85,.90)*.8 if jr else V(.30,.46,.48)*.80))
    pl=pon_y(C,[(cj[0]+(rj+.010)*np.cos(a)*1.0,cj[2]+(rj+.012)*np.sin(a)*.80) for a in np.radians(np.linspace(28,152,9))]); c=c*(1-raya(Q,pl,.0036)[:,None]*V(.42,.60,.62)*.75)
    oj=pon_y(C,[(cj[0]+(rj+.016)*np.cos(a)*.92,cj[2]+(rj+.020)*np.sin(a)*.86) for a in np.radians(np.linspace(-150,-38,9))]); c=c*(1-raya(Q,oj,.0042)[:,None]*V(.30,.46,.46)*(.75 if jr else .42 if ra else .20)); c=c*(1+raya(Q,oj+V(0,0,.010),.006)[:,None]*(.07 if jr else .05))
    # nariz: aletas, orificios, lado del puente y brillo
    al=C.f["nariz"]["ala"]; c=c*(1-(np.exp(-((norma(Q-V(al[0],T[1]+f["nariz"]["r"][1]*.62,T[2]-.006))-al[1]*1.12)/.006)**2)*(x>al[0]*.9)*delante)[:,None]*V(.30,.50,.52)*.55); ho=g((.0165 if jr else .015,T[1]+.018,T[2]-f["nariz"]["r"][2]*.80),(.0115,.016,.0075)); c=suma(c,K(74,34,26),np.clip(ho*1.5,0,1)*.80*paso(-q[:,2],.05,.45)); c=c*(1-(g((0,T[1]+.05,T[2]-f["nariz"]["r"][2]-.010),(.040,.05,.012)))[:,None]*V(.22,.36,.38)*.8)
    lu=.12*g(T+V(-.010,-.02,.014),(.017,.05,.012))*(p[:,0]<.02)+.06*np.exp(-(x/.011)**2)*paso(z,T[2]+.02,T[2]+.05)*(1-paso(z,.33,.36))*delante+.055*g((.118,T[1]+.07,cj[2]-.070),(.040,.09,.018))+.05*g((0,-.30,.44),(.10,.2,.05))
    # pliegue de la sonrisa
    c=c*(1-raya(Q,C.pliegue,.0052)[:,None]*V(.26,.44,.46)*(.95 if jr else .72 if ra else .42)); c=c*(1+raya(Q,C.pliegue+V(.013,0,.004),.010)[:,None]*.05)
    # labios
    e,t=poli(p,C.boca); h=z-np.interp(p[:,0],C.boca[:,0],C.boca[:,2]); u=np.clip(np.abs(p[:,0])/b[0],0,1.2); la=f["boca"]["labio"]; gi=(.0225 if jr else .0165 if ra else .0265)*np.clip(1-u**2.4,0,1)**.8; gs=(.0125 if jr else .0090 if ra else .0165)*np.clip(1-u**1.9,0,1)*(1-.28*np.exp(-(p[:,0]/.009)**2)); li=np.where(h<0,1-paso(-h,gi*.80,gi*1.12+.0012),1-paso(h,gs*.78,gs*1.15+.0012))*(u<1.02)*(p[:,1]<-.2)*delante
    lab=K(190,104,88) if jr else K(222,144,124) if ra else K(214,122,114); c=suma(c,lab*(1+.05*ruido(p*V(1,1,.25),260.))[:,None]*(1-.20*(h>0))[:,None]*(1+.16*np.exp(-((h+gi*.45)/(.006))**2)*(h<0))[:,None],np.clip(li,0,1)*(.62 if jr else .66 if ra else .74)); c=c*(1-(np.exp(-(e/.0030)**2)*(u<1.03)*delante)[:,None]*V(.62,.78,.78)*.92); c=c*(1-g(b+V(.006,.0,.0),(.010,.05,.009))[:,None]*V(.30,.45,.45)); c=c*(1-(np.exp(-((h+gi+.008)/.0065)**2)*(u<.62)*delante*(z>.05))[:,None]*V(.20,.33,.34)*.8)
    # arrugas
    if jr or ra:
        for L,w in(([(-.100,.474),(-.05,.483),(0,.477),(.05,.484),(.104,.472)],.24),([(-.082,.450),(-.03,.456),(.01,.450),(.055,.457),(.090,.449)],.20)) if ra else (([(-.095,.452),(-.05,.460),(0,.455),(.05,.461),(.098,.450)],.42),([(-.075,.428),(-.03,.433),(.01,.428),(.055,.434),(.085,.427)],.34)): c=c*(1-raya(p,pon_y(C,L),.0030)[:,None]*V(.30,.44,.45)*w); c=c*(1+raya(p,pon_y(C,np.array(L)+(0,.0065)),.0040)[:,None]*.04)
        ex=cj[0]+rj*.93
        for dx,dz,w in((.040,.016,.60),(.044,-.002,.70),(.036,-.019,.55)): c=c*(1-raya(Q,pon_y(C,[(ex+.006,cj[2]+dz*.25),(ex+dx*.55,cj[2]+dz*.8),(ex+dx,cj[2]+dz*1.35)]),.0026)[:,None]*V(.32,.48,.50)*w)
        for s_ in(.011,): c=c*(1-raya(Q,pon_y(C,[(s_,.352),(s_+.002,.372),(s_-.001,.392)]),.0028)[:,None]*V(.30,.44,.46)*.42)
        for X,Z,r in () if ra else ((.142,.262,.0030),(.112,.176,.0024),(-.156,.226,.0026)): w=np.exp(-(((p[:,0]-X)**2+(z-Z)**2)/r**2)**2)*delante; c=suma(c,K(112,66,48),w*.75)
    c=c*(1+lu)[:,None]
    # barba de un dia / bozo
    a_,po,_=esfer(p)
    if jr or ra:
        man=paso(po+3*ruido(p,30.),98,122)*paso(a_,40,58)*(1-paso(a_,88,102))*(1-.88*paso(-z,.005,.050)); men=paso(-z,-.105,-.055)*(1-paso(a_,55,75))*(1-.88*paso(-z,.005,.050)); big=paso(z,b[2]-.0,b[2]+.010)*(1-paso(z,T[2]-.055,T[2]-.040))*(1-paso(x,b[0]*.80,b[0]*1.12))*(z>.12)*(h>gs*.9); per=np.exp(-((x-b[0]-.010)/.022)**2)*(z<b[2]+.004)*(z>.04); bar=np.clip(np.maximum(np.maximum(man*(z<.24),men),np.maximum(big*.95,per*.9)),0,1)*(1-np.clip(li,0,1))*no*paso(p[:,1]*-1,-.06,.05); bar=bar*(.52 if ra else 1.)*(1-.65*g((.105,T[1]+.08,T[2]-.010),(.045,.10,.040)))
        gr=np.clip(.5+.9*ruido(p*V(1,1,.45),560.)+.4*ruido(p*V(1,1,.5),900.,3),0,1); c=suma(c,K(118,100,90),bar*(.26+.30*gr)); bl=paso(ruido(p*V(1,1,.45),420.,7),.30,.75)*bar; c=suma(c,K(196,186,176),bl*.30)
    else:
        boz=paso(h,gs*1.0,gs+.004)*(1-paso(h,.026,.036))*(1-paso(x,b[0]*.62,b[0]*1.05))*(z>.12)*delante*(.55+.45*paso(x,.006,.020)); s_=np.clip(.45+.9*ruido(p*V(1,1,.40),520.),0,1); c=suma(c,K(120,86,68),boz*(.26+.44*s_)); men=np.exp(-((z-.030)/.020)**2)*(1-paso(x,.030,.055))*delante; c=suma(c,K(170,128,106),men*s_*.22)
    # cuero cabelludo bajo el pelo
    dd=dentro2(a_,po,BORDE[n])+1.2*ruido(p,90.)+2.6*ruido(p*V(1,1,.35),330.); cu_=paso(dd,-5.,3.)*paso(ore,.004,.012); hebra=np.clip(.5+.6*ruido(p*V(1,1,.25),330.),0,1)[:,None]
    if ra: gl=(paso(a_,46,62)*(1-paso(a_,112,150))*paso(po,60,76))[:,None]; base=(K(84,68,58)*(1-gl)+K(162,158,154)*gl)*(.75+.5*hebra)
    elif jr: gl=(paso(a_,48,66)*(1-paso(a_,112,150))*paso(po,62,84))[:,None]; base=(K(44,38,36)*(1-gl)+K(128,122,117)*gl)*(.75+.5*hebra)
    else: base=K(46,35,29)*(.75+.5*hebra)
    c=suma(c,K(1,1,1)*0,cu_*0)*(1-cu_[:,None])+base*cu_[:,None]
    c=cejas(n,C,p,Q,c); return np.clip(c,0,1).astype(F4)
