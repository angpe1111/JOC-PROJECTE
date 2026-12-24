# Proporciones finales. Cada personaje se esculpe y se pinta con sus medidas de taller (cuerpos.py) y aqui se pasa a las de verdad:
# cabeza mas pequena, cuello y torso cortos y piernas largas. La estatura no cambia. Vale para la malla y para el esqueleto.
from pesos import *
ESTATURA=1.975; CAB=.82; PIV=V(0,-.112,1.303)                     # la cabeza encoge desde la barbilla
#        altura de taller -> altura final: suelo, bajo del pantalon, rodilla, tiro, cadera, bajo de la camiseta, cintura, pecho, hombro, cuello
ALTO={"camiseta":[(0,0),(.105,.105),(.315,.455),(.455,.776),(.500,.814),(.585,.876),(.74,.977),(.97,1.148),(1.112,1.268),(1.182,1.332),(1.262,1.398),(1.34,1.448)],
      "sudadera":[(0,0),(.105,.105),(.315,.455),(.455,.776),(.500,.814),(.585,.870),(.74,.970),(.97,1.138),(1.112,1.256),(1.182,1.318),(1.262,1.385),(1.34,1.448)]}
ANCHO=[(0,1.),(.105,1.),(.315,.97),(.455,.95),(.60,.925),(.75,.92),(.97,.955),(1.10,.99),(1.18,1.),(1.35,1.)]
PIE_=.92                                                         # zapatos
def mono(T):
    """curva suave que nunca retrocede (Fritsch-Carlson), tabulada"""
    x,y=[np.array(q,float) for q in zip(*T)]; h=np.diff(x); d=np.diff(y)/h; m=np.r_[d[0],np.where(d[:-1]*d[1:]>0,3*(h[:-1]+h[1:])/((2*h[1:]+h[:-1])/np.maximum(d[:-1],1e-9)+(h[1:]+2*h[:-1])/np.maximum(d[1:],1e-9)),0),d[-1]]; X=np.linspace(x[0],x[-1],3000); i=np.clip(np.searchsorted(x,X)-1,0,len(h)-1); t=(X-x[i])/h[i]
    Y=(2*t**3-3*t**2+1)*y[i]+(t**3-2*t**2+t)*h[i]*m[i]+(-2*t**3+3*t**2)*y[i+1]+(t**3-t**2)*h[i]*m[i+1]; k0,k1=m[0],m[-1]
    return lambda z: np.where(z<x[0],y[0]+(z-x[0])*k0,np.where(z>x[-1],y[-1]+(z-x[-1])*k1,np.interp(z,X,Y)))
class Proporcion:
    def __init__(s,n):
        prepara(n); s.n=n; t=cu.CUERPOS[n]["tipo"]; s.g=mono(ALTO[t]); s.w=lambda z,T=np.array(ANCHO): np.interp(z,T[:,0],T[:,1]); s.menton=ESTATURA-(ESTATURA-PIV[2])*CAB; s.dh=float(s.g(cu.HOMBRO[2]))-cu.HOMBRO[2]
    def tronco(s,P): z=P[:,2]; w=s.w(z); return np.stack([P[:,0]*w,-.115+(P[:,1]+.115)*w,s.g(z)],1)
    def cabeza(s,P): return V(0,PIV[1],s.menton)+(P-PIV)*CAB
    def cuello(s,P): k=paso(P[:,2],1.20,1.34)[:,None]; return s.tronco(P)*(1-k)+s.cabeza(P)*k
    def brazo(s,P): return P+V(0,0,s.dh)
    def pie(s,P): c=V(.150,-.080,0)*np.stack([np.where(P[:,0]>=0,1,-1),np.ones(len(P)),np.ones(len(P))],1); return c+(P-c)*PIE_
    def malla(s,base,P):
        """vertices de una pieza, de taller a final"""
        P=np.asarray(P,float)
        if base in("zapato","cordones"): return s.pie(P)
        if base=="cinta": a=np.array([[.134,-.283,.598]]); return P+(s.tronco(a)-a)
        W=pesos(base,P.astype(F4)); R=np.zeros_like(P); T=np.zeros(len(P))
        for b,w in W.items():
            k=b.replace("Left","").replace("Right",""); f=s.brazo if k in("Arm","ForeArm") or k.startswith("Hand") else s.cuello if k=="Neck" else s.cabeza if k=="Head" or k.startswith("Coleta") else s.pie if k in("Foot","ToeBase") and base!="pantalon" else s.tronco
            R+=f(P)*w[:,None]; T+=w
        return R/T[:,None]
    def junta(s,de,p):
        """una articulacion del esqueleto; de: con que parte se mueve (tronco, brazo, cabeza, pie)"""
        return tuple(float(x) for x in getattr(s,de)(np.array([p],float))[0])
