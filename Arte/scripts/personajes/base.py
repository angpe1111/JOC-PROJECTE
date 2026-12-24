# Herramientas de modelado por campos de distancia (sirve en Blender y en Python normal)
import numpy as np
F4=np.float32
def V(*a): return np.array(a,F4)
def norma(v): return np.sqrt((v*v).sum(-1))
def smin(a,b,k): h=np.maximum(k-np.abs(a-b),0)/k; return np.minimum(a,b)-h*h*k*.25
def smax(a,b,k): return -smin(-a,-b,k)
def paso(x,a,b): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def rot(ex=0,ey=0,ez=0):
    ex,ey,ez=np.radians([ex,ey,ez]); c,s=np.cos,np.sin
    X=np.array([[1,0,0],[0,c(ex),-s(ex)],[0,s(ex),c(ex)]]); Y=np.array([[c(ey),0,s(ey)],[0,1,0],[-s(ey),0,c(ey)]]); Z=np.array([[c(ez),-s(ez),0],[s(ez),c(ez),0],[0,0,1]])
    return (Z@Y@X).astype(F4)
def elip(P,c,r,R=None):
    q=P-V(*c)
    if R is not None: q=q@R           # R lleva de local a mundo
    r=V(*r); k0=norma(q/r); k1=norma(q/(r*r)); return k0*(k0-1)/np.maximum(k1,1e-6)
def bola(P,c,r): return norma(P-V(*c))-r
def cono(P,a,b,ra,rb):
    a=V(*a); b=V(*b); d=b-a; t=np.clip(((P-a)@d)/max(float(d@d),1e-9),0,1); return norma(P-a-t[:,None]*d)-(ra+(rb-ra)*t)
def poli(P,Q,r=None):
    """distancia a una polilinea Q (n,3); devuelve (dist, parametro 0..1). r: radios por punto"""
    Q=np.asarray(Q,F4); best=np.full(len(P),9.,F4); bt=np.zeros(len(P),F4); n=len(Q)-1
    for i in range(n):
        a,d=Q[i],Q[i+1]-Q[i]; t=np.clip(((P-a)@d)/max(float(d@d),1e-9),0,1); e=norma(P-a-t[:,None]*d)
        if r is not None: e=e-(r[i]+(r[i+1]-r[i])*t)
        m=e<best; best[m]=e[m]; bt[m]=(i+t[m])/n
    return best,bt
def caja(P,c,h,r=0,R=None):
    q=P-V(*c)
    if R is not None: q=q@R
    q=np.abs(q)-V(*h)+r; return norma(np.maximum(q,0))+np.minimum(q.max(-1),0)-r
def curva(xs,ys):
    """spline cubica natural -> funcion"""
    x=np.asarray(xs,float); y=np.asarray(ys,float); o=np.argsort(x); x=x[o]; y=y[o]; n=len(x); h=np.diff(x); A=np.eye(n); b=np.zeros(n)
    for i in range(1,n-1): A[i,i-1]=h[i-1]; A[i,i]=2*(h[i-1]+h[i]); A[i,i+1]=h[i]; b[i]=6*((y[i+1]-y[i])/h[i]-(y[i]-y[i-1])/h[i-1])
    m=np.linalg.solve(A,b)
    def f(t):
        t=np.clip(np.asarray(t,float),x[0],x[-1]); i=np.clip(np.searchsorted(x,t)-1,0,n-2); hh=h[i]; u=(x[i+1]-t)/hh; v=(t-x[i])/hh
        return (u*y[i]+v*y[i+1]+((u**3-u)*m[i]+(v**3-v)*m[i+1])*hh*hh/6).astype(F4)
    return f
def grad(f,P,e=.0015):
    g=np.empty_like(P)
    for i in range(3):
        d=np.zeros(3,F4); d[i]=e; g[:,i]=(f(P+d)-f(P-d))/(2*e)
    return g
def grad1(f,P,d0,e=.0012):
    g=np.empty_like(P)
    for i in range(3): d=np.zeros(3,F4); d[i]=e; g[:,i]=(f(P+d)-d0)/e
    return g
def tabla(xs,ys,n=600):
    """como curva() pero tabulada: mucho mas rapida"""
    c=curva(xs,ys); X=np.linspace(min(xs),max(xs),n); Y=c(X); return lambda t: np.interp(t,X,Y).astype(F4)
from concurrent.futures import ThreadPoolExecutor
HILOS=ThreadPoolExecutor(10)
def trozos(f,P,n=30000):
    """evalua f por trozos en varios hilos"""
    if len(P)<=n: return f(P)
    return np.concatenate(list(HILOS.map(f,[P[i:i+n] for i in range(0,len(P),n)])))
def malla(f,lo,hi,h,basto=4,pulir=1,quads=True):
    """superficie f=0 dentro de la caja: evalua grueso y luego fino solo junto a la superficie"""
    import openvdb as vdb
    lo=np.array(lo,F4); hi=np.array(hi,F4); nb=np.ceil((hi-lo)/(h*basto)).astype(int)+1; g=[lo[i]+np.arange(nb[i],dtype=F4)*h*basto for i in range(3)]
    X=np.stack(np.meshgrid(*g,indexing='ij'),-1).reshape(-1,3); D=trozos(f,X).reshape(nb)
    C=sum(D[i:nb[0]-1+i,j:nb[1]-1+j,k:nb[2]-1+k] for i in(0,1) for j in(0,1) for k in(0,1))/8
    M=np.min([np.abs(D[i:nb[0]-1+i,j:nb[1]-1+j,k:nb[2]-1+k]) for i in(0,1) for j in(0,1) for k in(0,1)],0)
    sg=np.sign(D); mix=np.max([sg[i:nb[0]-1+i,j:nb[1]-1+j,k:nb[2]-1+k] for i in(0,1) for j in(0,1) for k in(0,1)],0)!=np.min([sg[i:nb[0]-1+i,j:nb[1]-1+j,k:nb[2]-1+k] for i in(0,1) for j in(0,1) for k in(0,1)],0)
    act=(np.abs(C)<h*basto*1.3)|(M<h*basto*.6)|mix; tope=3*h
    A=np.repeat(np.repeat(np.repeat(np.clip(C,-tope,tope),basto,0),basto,1),basto,2).astype(F4)
    ids=np.argwhere(act); o=np.stack(np.meshgrid(*[np.arange(basto)]*3,indexing='ij'),-1).reshape(-1,3)
    I=(ids[:,None,:]*basto+o[None]).reshape(-1,3); P=lo+I.astype(F4)*h; d=trozos(f,P); A[I[:,0],I[:,1],I[:,2]]=np.clip(d,-tope,tope)
    G=vdb.FloatGrid(tope); G.copyFromArray(A,tolerance=0.0); 
    if quads: p,q=G.convertToQuads(isovalue=0.0); t=None
    else: p,t,q=G.convertToPolygons(isovalue=0.0,adaptivity=0.0)
    p=(lo+np.asarray(p,F4)*h).astype(F4)
    for _ in range(pulir):
        d=trozos(f,p); g=grad1(lambda x:trozos(f,x),p,d,h*.4); p=p-np.clip(d/np.maximum((g*g).sum(1),.15),-h,h)[:,None]*g
    return p,np.asarray(q)
def ruido(P,esc,sem=0):
    """ruido suave 3D (valor) entre -1 y 1"""
    q=P*esc+sem*17.31; i=np.floor(q).astype(np.int64); f=(q-i).astype(F4); f=f*f*(3-2*f); r=0
    def h(a,b,c): 
        n=(a*374761393+b*668265263+c*2147483647+sem*1274126177)&0xffffffff; n=((n^(n>>13))*1274126177)&0xffffffff; return ((n^(n>>16))&0xffff).astype(F4)/32767.5-1
    for a in(0,1):
        for b in(0,1):
            for c in(0,1): r=r+h(i[:,0]+a,i[:,1]+b,i[:,2]+c)*(f[:,0] if a else 1-f[:,0])*(f[:,1] if b else 1-f[:,1])*(f[:,2] if c else 1-f[:,2])
    return r
