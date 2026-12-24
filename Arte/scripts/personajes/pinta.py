# Pinta el atlas de un personaje a partir de los bocetos. python pinta.py Nombre [lado]
import sys,time,cv2; from pintura import *
n=sys.argv[1]; L=int(sys.argv[2]) if len(sys.argv)>2 else 2048; t0=time.time(); G=np.load(AQ+f"{n}_geo.npz"); Vv,Nn,Ff,Uu,PI,AO,NOM=[G[k] for k in("V","N","F","UV","pi","AO","nombres")]; AT=G["AT"]
C=Cabeza(n); M=Muestra(False); pj=(globals().get(n) or Albert)(); pj.cp=cu.CUERPOS[n]["pantalon"]; DZ=cu.DZ
# --- que punto del cuerpo cae en cada texel
idt=np.full((L,L),-1,np.int32); BA=np.zeros((L,L,3),F4); T=Uu*L-.5; T[:,:,1]=L-1-T[:,:,1]; lo=np.floor(T.min(1)).astype(int); hi=np.ceil(T.max(1)).astype(int); tam=(hi-lo).max(1)+1
for S in(4,8,16,32,64,128,256,512,1024):
    I=np.where((tam<=S)&(tam>S//2 if S>4 else True))[0]
    for k in range(0,len(I),max(1,6000000//(S*S))):
        i=I[k:k+max(1,6000000//(S*S))]; g=np.stack(np.meshgrid(np.arange(S),np.arange(S)),-1).reshape(-1,2); X=lo[i][:,None,:]+g[None]; a,b,c=T[i,0],T[i,1],T[i,2]; d=((b-a)[:,0]*(c-a)[:,1]-(b-a)[:,1]*(c-a)[:,0]); d=np.where(np.abs(d)<1e-9,1e-9,d)
        q=X-a[:,None]; v=(q[:,:,0]*(c-a)[:,None,1]-q[:,:,1]*(c-a)[:,None,0])/d[:,None]; w=((b-a)[:,None,0]*q[:,:,1]-(b-a)[:,None,1]*q[:,:,0])/d[:,None]; u=1-v-w; e=-.02; ok=(u>=e)&(v>=e)&(w>=e)&(X>=0).all(2)&(X<L).all(2); r,s=np.where(ok); x,y=X[r,s,0],X[r,s,1]; idt[y,x]=i[r]; BA[y,x]=np.stack([u[r,s],v[r,s],w[r,s]],1)
ys,xs=np.where(idt>=0); tr=idt[ys,xs]; ba=BA[ys,xs]; P=(Vv[Ff[tr]]*ba[:,:,None]).sum(1).astype(F4); N=(Nn[Ff[tr]]*ba[:,:,None]).sum(1).astype(F4); N/=np.maximum(norma(N),1e-6)[:,None]; A=(AO[Ff[tr]]*ba).sum(1); At=(AT[Ff[tr]]*ba[:,:,None]).sum(1); At[:,3]=AT[Ff[tr][:,0],3]; pi=PI[tr]; col=np.zeros((len(P),3),F4); alfa=np.ones(len(P),F4); print("texeles",len(P),round(len(P)/L/L*100),"%",round(time.time()-t0,1))
SOMBRA=dict(Piel=(.45,.75,.85),Pelo=(.5,.55,.6)); 
def oscurece(c,a,parte,f=.75): k=np.array(SOMBRA.get(parte,(.75,.75,.72)),F4)*f; return c*(1-(1-a)[:,None]*k)
import caras
for j,(nom,parte) in enumerate(NOM):
    m=pi==j
    if not m.any(): continue
    b=nom.split(".")[0]; p,q,a=P[m],N[m],A[m]; caras.AT=At[m]
    if b in("cabeza","ojo"): c=caras.pinta(n,b,p-DZ,q,C,M,a)
    elif b in("zapato","cordones"): c=caras.zapato(n,b,p,q,a)
    elif hasattr(caras,"extra_"+b): c=getattr(caras,"extra_"+b)(n,p-DZ if b in("gafas","aro","auricular","pelo") else p,q,C,M,a)
    elif hasattr(pj,b): c=getattr(pj,b)(p,q,M); c=caras.tinte(n,b,c,p,q)
    else: c=np.full((len(p),3),.5,F4)
    if b=="torso" and n in("Albert","JoanRamon","Raul"): alfa[m]=1-pj.dibujo(p,q,M)      # el color de jugador respeta el estampado
    col[m]=np.clip(oscurece(c,np.clip((a-.30)/.55,0,1),parte,.0 if b=="ojo" else .55 if b!="cabeza" else .45),0,1)
im=np.zeros((L,L,4),F4); im[ys,xs]=np.concatenate([col,alfa[:,None]],1); falta=(idt<0).astype(np.uint8); _,lab=cv2.distanceTransformWithLabels(falta,cv2.DIST_L2,5,labelType=cv2.DIST_LABEL_PIXEL); yy,xx=np.where(falta==0); Lk=np.zeros(lab.max()+1,int); Lk[lab[yy,xx]]=np.arange(len(yy)); i=Lk[lab]; im=im[yy[i],xx[i]]
cv2.imwrite(AQ+f"{n}_color.png",(np.clip(im if alfa.min()<1 else im[:,:,:3],0,1)[:,:,[2,1,0,3] if alfa.min()<1 else [2,1,0]]*255+.5).astype(np.uint8)); print("PINTADO",n,round(time.time()-t0,1))
