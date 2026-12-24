# Barba de Albert: volumen segun la mancha oscura del boceto y relleno por debajo de la mandibula
from cabezas import *; import os
AQ=os.path.dirname(os.path.abspath(__file__))+"/o/"
ZONA=[(-9,128),(-9,164),(60,162),(90,156),(97,142),(94,128),(86,117),(76,108),(66,101),(54,97),(46,108),(39,114),(30,119),(18,126)]
_m=[]
def mascara(U):
    if not _m: _m.append(np.load(AQ+"al_barba.npy"))
    I=_m[0]; h,w=I.shape; x=np.clip(U[:,0],0,w-1.01); y=np.clip(U[:,1],0,h-1.01); i=x.astype(int); j=y.astype(int); fx=x-i; fy=y-j; return ((I[j,i]*(1-fx)+I[j,i+1]*fx)*(1-fy)+(I[j+1,i]*(1-fx)+I[j+1,i+1]*fx)*fy).astype(F4)
def region(P): a,b,_=esfer(P); return dentro2(a,b,ZONA)
def grosor(CA,P,N):
    """cuanto sobresale la barba (m)"""
    g=np.zeros(len(P),F4); E=V(-1,1,1)
    for e in(V(1,1,1),E): U,_=CA.D.px(P*e); v=np.maximum((N*e)@CA.ojo,0); g=np.maximum(g,mascara(U)*paso(v,.10,.45))
    r=paso(region(P),-3.,6.)*paso(P[:,2],-.045,-.005); g=np.maximum(g,r*.9); g=g*paso(CA.C.oreja(np.abs(P*V(1,0,0))+P*V(0,1,1)),.004,.016); return g*(.0095+.0022*ruido(P*V(1,1,.40),95.)+.0015*ruido(P*V(1,1,.45),190.,2))*(P[:,1]<.02)
def fondo(P,N,base,CA):
    """pelo de barba pintado donde el dibujo no llega"""
    q=P*V(1,1,.32); f=np.clip(.5+.55*ruido(q,240.)+.45*ruido(q,480.,2)+.25*ruido(P,30.,4),0,1); c=V(.17,.15,.145)*(1-f)[:,None]+V(.50,.48,.465)*f[:,None]*(.75+.35*paso(-P[:,2],-.12,.02))[:,None]; w=paso(region(P)+3*ruido(P*V(1,1,.4),200.),-3.,3.)*paso(P[:,2]+.010*ruido(P*V(1,1,.4),220.),-.045,-.015); w=np.maximum(w,mascara(CA.D.px(P)[0])*(P[:,1]<-.12))*paso(CA.C.oreja(np.abs(P*V(1,0,0))+P*V(0,1,1)),.002,.010); return base*(1-w[:,None])+c*w[:,None]
