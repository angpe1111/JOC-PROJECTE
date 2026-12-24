# Usa el boceto como pintura de la piel: ajusta la camara del dibujo a la cabeza esculpida y lo proyecta
import sys; from cabezas import *
FOT="fotos/"
# puntos del dibujo (pixeles): nombre -> (x,y); "-" = lado x<0 del personaje
PUNTOS={"Clement":dict(arch="cl_ia.jpg",yaw=17,p={"ojo-":(594.8,362),"ojo+":(711.6,360.4),"nariz":(640,413),"boca-":(589.2,466),"boca+":(720,460),"boca1-":(610,474.5),"boca1+":(683,474),"boca0":(646,478.8),"bajo":(646,448.5),"ala-":(599,415),"ala+":(681,415),"cejaA-":(615,308),"cejaB-":(586,300),"cejaC-":(554,324),"cejaA+":(662,302),"cejaB+":(692,300),"cejaC+":(757,325),"menton":(654,567),"orejaT+":(856,345),"orejaB+":(812,456),"coron":(698,163)}),
"Albert":dict(arch="al_ia.jpg",yaw=-9,p={"ojo-":(678,296),"ojo+":(781.6,296.4),"nariz":(740,346),"boca-":(671.2,384),"boca+":(788,390),"boca1-":(702,396),"boca1+":(766,398),"boca0":(736,402),"bajo":(737,371),"ala-":(701,350),"ala+":(778,350),"cejaA-":(721,243),"cejaB-":(692,240),"cejaC-":(632,273),"cejaA+":(760,246),"cejaB+":(792,244),"cejaC+":(820,273),"menton":(736,492),"orejaT-":(566,298),"orejaB-":(588,386)})}
def marcas(C):
    f=C.f; c=C.c_ojo; r=f["ojo"]["r"]; T=C.punta; o=f["oreja"]; M={}
    for s,g in((1,"+"),(-1,"-")):
        e=V(s,1,1); M["ojo"+g]=(c+V(0,-r,0))*e; M["boca"+g]=C.boca[-1]*e; M["boca1"+g]=C.boca[11]*e; M["ala"+g]=(T+V(f["nariz"]["r"][0],.012,-.002))*e
        for k,i in(("A",0),("B",4),("C",8)): M["ceja"+k+g]=C.ceja[i]*e
        cc,back,e2,w=C.m_oreja; M["orejaT"+g]=(cc+e2*o["alto"]*.97+back*.01)*e; M["orejaB"+g]=(cc-e2*o["alto"]*.97-back*o["ancho"]*.1)*e
    M["nariz"]=T+V(0,-f["nariz"]["r"][1],0); M["boca0"]=C.boca[7]; M["bajo"]=T+V(0,-.004,-f["nariz"]["r"][2]); M["menton"]=V(0,float(C.cf(.02))+.02,0.0); M["coron"]=V(0,-.03,f["H"]); return M
class Dibujo:
    def __init__(s,nombre,C):
        D=PUNTOS[nombre]; M=marcas(C); s.k=[k for k in D["p"]]; A=np.array([M[k] for k in s.k]); B=np.array([D["p"][k] for k in s.k],F4); s.A,s.B=A,B
        x=np.array([D["yaw"],0,0,1/.00151,698 if nombre=="Clement" else 708,567 if nombre=="Clement" else 490],float); w=np.array([.35 if k.startswith("oreja") or k in("coron",) else .6 if k.startswith("ceja") else 1 for k in s.k])
        def res(x): return ((s.cam(A,x)[:,:2]-B)*w[:,None]).ravel()
        for _ in range(30):
            r=res(x); J=np.stack([(res(x+np.eye(6)[i]*h)-r)/h for i,h in enumerate((.01,.01,.01,.01,.01,.01))],1); reg=np.diag([.5,4,4,.0001,0,0]); x=x-np.linalg.solve(J.T@J+reg,J.T@r+reg@np.array([0,x[1],x[2],0,0,0]))
        s.x=x; s.err=res(x).reshape(-1,2)
        # correccion fina: deformacion suave que clava cada rasgo
        Q=s.cam(A,x)[:,:2]; s.Q=Q; R=norma(Q[:,None]-Q[None]); s.fi=lambda d: np.exp(-(d/75.)**2); G=s.fi(R)+np.eye(len(Q))*.15; s.w=np.linalg.solve(G,B-Q)
    def cam(s,P,x=None):
        x=s.x if x is None else x; R=rot(ex=x[1],ey=x[2],ez=0)@rot(ez=-x[0]) if False else rot(ey=x[2])@rot(ex=x[1])@rot(ez=-x[0]); q=P@R.T
        return np.stack([x[4]+q[:,0]*x[3],x[5]-q[:,2]*x[3],q[:,1]],1)
    def vista(s): x=s.x; R=rot(ey=x[2])@rot(ex=x[1])@rot(ez=-x[0]); return -(R.T@V(0,1,0))*-1   # direccion que se aleja de la camara
    def px(s,P):
        q=s.cam(P); d=np.zeros((len(P),2),F4)
        for i in range(len(s.Q)): d+=s.fi(norma(q[:,:2]-s.Q[i]))[:,None]*s.w[i]
        return (q[:,:2]+d).astype(F4),q[:,2]
if __name__=="__main__":
    import cv2
    for n in sys.argv[1:]:
        C=Cabeza(n); D=Dibujo(n,C); D.im=cv2.imread(FOT+PUNTOS[n]["arch"])[:,:,::-1].astype(F4)/255; print(n,"yaw %.1f pitch %.1f roll %.1f esc %.5f off %.0f %.0f"%(D.x[0],D.x[1],D.x[2],1/D.x[3],D.x[4],D.x[5])); 
        for k,e in zip(D.k,D.err): print("  ",k,e.round(1),end="")
        print()
        X=np.arange(-.30,.30,.001,F4); Z=np.arange(.62,-.06,-.001,F4); xx,zz=np.meshgrid(X,Z); pt=np.stack([xx.ravel(),np.full(xx.size,-.55,F4),zz.ravel()],1); F=lambda P:C.piel(P)
        for _ in range(26): pt[:,1]+=np.clip(trozos(F,pt),-.02,.05)*.9
        u,_=D.px(pt); im=cv2.remap(D.im,u[:,0].reshape(xx.shape),u[:,1].reshape(xx.shape),cv2.INTER_CUBIC); im[np.abs(trozos(F,pt)).reshape(xx.shape)>.01]=1
        im=cv2.flip(im,1) if False else im; cv2.imwrite(f"o/chart_{n}.png",(np.clip(im,0,1)[:,:,::-1]*255).astype(np.uint8)); np.save(f"o/chart_{n}.npy",pt.reshape(*xx.shape,3))
