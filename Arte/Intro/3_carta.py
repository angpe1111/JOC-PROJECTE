# la carta del logo (sin el 9 grande ni el corazón, que van aparte) y su dorso, al doble de tamaño y con el borde recortado
from PIL import Image, ImageDraw; import numpy as np, cv2, json
CREMA=np.array([253,248,238.]); TINTA=np.array([33,25,17.]); NAR=np.array([209,88,36.]); X0,Y0,AN,AL=490,82,512,544; E=2
L=np.load("L.npy"); a=np.array(Image.open("logo.png").convert("RGB")).astype(np.float32); d=np.abs(a-CREMA).max(-1)
fuera=np.isin(L,[10,12,33,35,37,32,34,36]).astype(np.uint8); a[cv2.dilate(fuera,np.ones((7,7)))>0]=CREMA
d=np.abs(a-CREMA).max(-1); k=np.clip((d-10)/14,0,1)[...,None]; a=CREMA*(1-k)+a*k                      # el fondo, liso (sin el ruido de la compresión)
c=a[Y0:Y0+AL,X0:X0+AN].astype(np.float32)
g=cv2.resize(c,None,fx=E,fy=E,interpolation=cv2.INTER_LANCZOS4); b=cv2.GaussianBlur(g,(0,0),1.6); g=np.clip(g+.55*(g-b),0,255)
# silueta: todo lo que no se alcanza desde fuera sin cruzar el borde negro
d8=np.abs(cv2.resize(c,None,fx=E*4,fy=E*4,interpolation=cv2.INTER_CUBIC)-CREMA).max(-1); m=(d8<108).astype(np.uint8); f=m.copy(); cv2.floodFill(f,None,(0,0),2); sil=(f!=2).astype(np.uint8)
n,La,St,_=cv2.connectedComponentsWithStats(sil); sil=(La==1+np.argmax(St[1:,4])).astype(np.uint8)
alfa=cv2.resize(sil.astype(np.float32),(AN*E,AL*E),interpolation=cv2.INTER_AREA)
dist=cv2.distanceTransform((alfa>.98).astype(np.uint8),cv2.DIST_L2,5); g[dist<3.2]=TINTA
def guarda(rgb,al,n): Image.fromarray(np.dstack([rgb,al*255]).round().clip(0,255).astype(np.uint8),"RGBA").save(n)
guarda(g,alfa,"Carta.png")
# las cuatro esquinas (como si no fueran redondas): una recta por lado
cs=max(cv2.findContours(sil,cv2.RETR_EXTERNAL,cv2.CHAIN_APPROX_NONE)[0],key=len)[:,0,:].astype(np.float32)/(E*4)+[X0,Y0]
def recta(sel): p=cs[sel]; vx,vy,x,y=cv2.fitLine(p.astype(np.float32),cv2.DIST_HUBER,0,.01,.01).ravel(); return np.array([vx,vy]),np.array([x,y])
x,y=cs.T
lados=dict(izq=recta((x<x.min()+75)&(y>200)&(y<540)),der=recta((x>x.max()-80)&(y>160)&(y<510)),arr=recta((y<150)&(x>560)&(x<840)),aba=recta((y>585)&(x>650)&(x<930)))
def cruce(p,q): t=np.linalg.solve(np.array([p[0],-q[0]]).T,q[1]-p[1]); return p[1]+p[0]*t[0]
Q=np.array([cruce(lados["arr"],lados["izq"]),cruce(lados["arr"],lados["der"]),cruce(lados["aba"],lados["der"]),cruce(lados["aba"],lados["izq"])]); print("esquinas",Q.round(1).tolist())
an=(np.linalg.norm(Q[1]-Q[0])+np.linalg.norm(Q[2]-Q[3]))/2; al=(np.linalg.norm(Q[3]-Q[0])+np.linalg.norm(Q[2]-Q[1]))/2; ce=Q.mean(0); eje=((Q[3]-Q[0])/np.linalg.norm(Q[3]-Q[0])+(Q[2]-Q[1])/np.linalg.norm(Q[2]-Q[1])); eje/=np.linalg.norm(eje); print("ancho %.1f alto %.1f"%(an,al),"centro",ce.round(1),"eje largo",eje.round(4))
# dorso, en plano recto a 4x y luego llevado a la forma de la carta
F=json.load(open("formas.json")); Z=4; W,H=int(round(an*Z)),int(round(al*Z)); im=Image.new("RGB",(W,H),tuple(CREMA.astype(int))); D=ImageDraw.Draw(im)
def rr(m,r,col,w=0): D.rounded_rectangle([m*Z,m*Z,W-m*Z-1,H-m*Z-1],r*Z,fill=None if w else col,outline=col if w else None,width=int(w*Z))
osc=tuple(int(v) for v in NAR*.86); n_=tuple(int(v) for v in NAR); cr=tuple(CREMA.astype(int))
rr(17,20,n_)
def pon(forma,cx,cy,s,col):
    R=np.array(F[forma],float); o=(R[:,:2].min(0)+R[:,2:].max(0))/2
    for x0,y0,x1,y1 in R: D.rectangle([(cx+(x0-o[0])*s)*Z,(cy+(y0-o[1])*s)*Z,(cx+(x1-o[0])*s)*Z-1,(cy+(y1-o[1])*s)*Z-1],fill=col)
px,py=41,37; nx,ny=int((an/2-34)//px)+1,int((al/2-34)//py)+1
for j in range(-ny,ny+1):
    for i in range(-nx,nx+1):
        cx,cy=an/2+(i+(.5 if j%2 else 0))*px,al/2+j*py
        if 40<cx<an-40 and 38<cy<al-38: pon("Corazoncito",cx,cy,.72,osc)
rr(25,13,cr,2.2)
s=1.9; pon("Corazon",an/2,al/2+2,s*1.0,cr)
for gx,gy in ((48,48),(an-48,48),(48,al-48),(an-48,al-48)): D.rectangle([(gx-7)*Z,(gy-7)*Z,(gx+7)*Z,(gy+7)*Z],fill=cr); D.rectangle([(gx-3)*Z,(gy-3)*Z,(gx+3)*Z,(gy+3)*Z],fill=n_)
S=np.array([[0,0],[W,0],[W,H],[0,H]],np.float32); T=((Q-[X0,Y0])*E*2).astype(np.float32); M=cv2.getPerspectiveTransform(S,T)
w=cv2.warpPerspective(np.array(im).astype(np.float32),M,(AN*E*2,AL*E*2),flags=cv2.INTER_AREA,borderValue=CREMA.tolist()); w=cv2.resize(w,(AN*E,AL*E),interpolation=cv2.INTER_AREA)
# el borde negro es el de la cara; por dentro de él, el dorso
b8=(d8>=108).astype(np.uint8)&sil; n,Lb,Sb,_=cv2.connectedComponentsWithStats(b8); i0=[i for i in range(1,n) if Sb[i,2]>AN*E*4*.8][0]; borde=(Lb==i0).astype(np.uint8)
h=1-borde; ff=h.copy(); cv2.floodFill(ff,None,tuple(int(v) for v in ((ce-[X0,Y0])*E*4)),2); dentro=cv2.resize((ff==2).astype(np.float32),(AN*E,AL*E),interpolation=cv2.INTER_AREA)[...,None]
guarda(w*dentro+TINTA*(1-dentro),alfa,"CartaDorso.png")
json.dump(dict(esquinas=Q.tolist(),centro=ce.tolist(),eje=eje.tolist(),ancho=float(an),alto=float(al),x0=X0,y0=Y0,an=AN,al=AL),open("carta.json","w"))
v=Image.new("RGB",(AN*E*2,AL*E),(120,150,150))
for i,n in enumerate(("Carta.png","CartaDorso.png")): t=Image.open(n); v.paste(t,(i*AN*E,0),t)
v.resize((AN*2,AL)).save("cartas.png")
