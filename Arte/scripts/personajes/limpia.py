# Prepara los bocetos: quita gafas, ojos, pendiente, logos y estampas; saca un mapa de relieve de las luces y sombras
import cv2, numpy as np, os
FOT="fotos/"; os.makedirs("o",exist_ok=True)
def lee(f): return cv2.imread(FOT+f)
def tapa(im,m,r=5): return cv2.inpaint(im,(m>0).astype(np.uint8)*255,r,cv2.INPAINT_TELEA)
def poligono(im,*P):
    m=np.zeros(im.shape[:2],np.uint8)
    for p in P: cv2.fillPoly(m,[np.array(p,np.int32)],255)
    return m
def elipse(im,*E):
    m=np.zeros(im.shape[:2],np.uint8)
    for (x,y,a,b,g) in E: cv2.ellipse(m,((float(x),float(y)),(2.*a,2.*b),float(g)),255,-1)
    return m
def relieve(im,mask=None,s1=1.2,s2=16):
    g=cv2.cvtColor(im,cv2.COLOR_BGR2LAB)[:,:,0].astype(np.float32)/255; w=np.ones_like(g) if mask is None else (mask>0).astype(np.float32)
    b=lambda x,s: cv2.GaussianBlur(x,(0,0),s); f=lambda s: b(g*w,s)/np.maximum(b(w,s),.05); return np.clip(f(s1)-f(s2),-.16,.16)*w
def fondo(im):
    c=im.astype(int); m=((c.min(2)>=236)&(c.max(2)-c.min(2)<14)).astype(np.uint8); n,l,st,_=cv2.connectedComponentsWithStats(m,connectivity=4); return np.isin(l,[i for i in range(1,n) if st[i,4]>1500]).astype(np.uint8)*255
def guarda(n,im,rel): np.save(f"o/{n}_im.npy",cv2.cvtColor(im,cv2.COLOR_BGR2RGB)); np.save(f"o/{n}_rel.npy",rel.astype(np.float32))
def hsv(im): h=cv2.cvtColor(im,cv2.COLOR_BGR2HSV).astype(int); return h[:,:,0],h[:,:,1],h[:,:,2]
def rellena_fondo(im,bg,r=25):
    """extiende los colores del personaje hacia fuera para que en los bordes no entre blanco"""
    m=cv2.dilate(bg,np.ones((7,7),np.uint8)); w=(m==0).astype(np.float32); out=im.astype(np.float32).copy(); 
    _,lab=cv2.distanceTransformWithLabels((m>0).astype(np.uint8),cv2.DIST_L2,5,labelType=cv2.DIST_LABEL_PIXEL); ys,xs=np.where(m==0); L=np.zeros(lab.max()+1,int); L[lab[ys,xs]]=np.arange(len(ys)); i=L[lab]; near=im[ys[i],xs[i]].astype(np.float32)
    sua=cv2.GaussianBlur(near,(0,0),3); out[m>0]=sua[m>0]; return out.astype(np.uint8)
# ------------------------------------------------ Clement
im=lee("cl_ia.jpg"); h,s,v=hsv(im); bg=fondo(im)
z=np.zeros(im.shape[:2],bool); z[308:425,512:850]=True; ojs=elipse(im,(594.8,362,27,23,0),(711.6,360.5,35,24,0))>0; osc=(v<128)&z&(np.arange(im.shape[0])[:,None]>330)&~ojs; ga=((((h>92)&(h<140)&(s>42)&(v<205))|osc)&z).astype(np.uint8)*255; nn,ll,ss,_=cv2.connectedComponentsWithStats(ga,connectivity=8); ga=(np.isin(ll,[i for i in range(1,nn) if ss[i,4]>=14])*255).astype(np.uint8); ga=cv2.dilate(ga,np.ones((5,5),np.uint8))
ga|=poligono(im,[(768,322),(840,342),(846,356),(800,346),(768,340)],[(524,330),(560,344),(560,356),(526,346)])
im0=rellena_fondo(im,bg); ga=cv2.dilate(ga,np.ones((3,3),np.uint8)); ca=tapa(im0,ga,7); ca=tapa(ca,elipse(im,(594.8,362,27.5,23.5,0),(711.6,360.5,35.5,24.5,0)),7); ca=tapa(ca,poligono(im,[(816,436),(842,436),(844,474),(814,476)]) & ~poligono(im,[(780,400),(815,400),(815,480),(780,480)]),6)
sa=cv2.cvtColor(ca,cv2.COLOR_BGR2HSV)[:,:,1]; val=((sa>40)&(bg==0)).astype(np.uint8); val=((bg==0)&(poligono(im,[(500,140),(900,140),(900,470),(806,470),(799,488),(788,506),(776,521),(760,535),(742,547),(720,557),(695,564),(655,568),(636,562),(618,552),(600,540),(586,527),(574,512),(564,496),(552,470),(500,470)])>0)).astype(np.uint8); val=cv2.erode(val,np.ones((9,9),np.uint8))
np.save("o/cl_val.npy",cv2.GaussianBlur(val.astype(np.float32),(0,0),2.5)); guarda("cl_cara",rellena_fondo(ca,bg),relieve(ca,255-bg))
cu=rellena_fondo(im,bg); guarda("cl",cu,relieve(im,255-bg))
lo=cu.copy(); m=poligono(im,[(708,718),(762,692),(804,722),(762,746)]); m[:,725:752]&=poligono(im,[(752,690),(752,790),(747,790),(747,690)])[:,725:752]; tela=cu[770:830,770:835]; T=np.tile(np.vstack([np.hstack([tela,tela[:,::-1]]),np.hstack([tela[::-1],tela[::-1,::-1]])]),(17,12,1))[:im.shape[0],:im.shape[1]].astype(np.float32); T+=cu[748:760,765:800].mean((0,1))-tela.mean((0,1)); a=cv2.GaussianBlur(m.astype(np.float32)/255,(0,0),1.5)[:,:,None]; lo=(cu*(1-a)+T*a).clip(0,255).astype(np.uint8); guarda("cl_sinlogo",lo,relieve(lo,255-bg))
cv2.imwrite("o/v1.png",cv2.resize(ca[150:580,520:900],None,fx=2,fy=2,interpolation=cv2.INTER_CUBIC))
# ------------------------------------------------ Albert
im=lee("al_ia.jpg"); h,s,v=hsv(im); bg=fondo(im)
fre=poligono(im,[(612,232),(606,190),(615,60),(832,60),(822,190),(820,232)])>0; pel=((v<150)&fre&(np.arange(im.shape[0])[:,None]<227)).astype(np.uint8)*255; pel=cv2.dilate(pel,np.ones((7,7),np.uint8)); im1=tapa(rellena_fondo(im,bg),pel,6)
ca=tapa(im1,elipse(im,(678,296,32.5,24.5,0),(781.6,296.4,27.5,24,0)),7)
sa=cv2.cvtColor(ca,cv2.COLOR_BGR2HSV)[:,:,1]; val=((bg==0)&(poligono(im,[(480,60),(900,60),(900,392),(838,392),(834,408),(824,424),(812,440),(800,455),(786,470),(770,484),(752,494),(730,499),(700,495),(676,486),(655,474),(637,460),(622,444),(608,426),(597,408),(589,392),(480,392)])>0)).astype(np.uint8); tee=((h>60)&(h<105)&(v<95)&(np.arange(im.shape[0])[:,None]>470)).astype(np.uint8); val[cv2.dilate(tee,np.ones((5,5),np.uint8))>0]=0; val=cv2.erode(val,np.ones((9,9),np.uint8)); np.save("o/al_val.npy",cv2.GaussianBlur(val.astype(np.float32),(0,0),2.5)); guarda("al_cara",rellena_fondo(ca,bg),relieve(ca,255-bg))
cu=rellena_fondo(im,bg); guarda("al",cu,relieve(im,255-bg))
P=poligono(im,[(612,618),(735,612),(738,608),(860,608),(863,745),(853,760),(850,822),(612,826)]); tela_m=(cv2.dilate(P,np.ones((9,9),np.uint8))==0)&(h>55)&(h<108)&(v<100)&(bg==0); yy,xx=np.mgrid[0:im.shape[0],0:im.shape[1]]; reg=(xx>556)&(xx<858)&(yy>575)&(yy<930)
def base2(x,y): x=(x-700)/150.; y=(y-720)/150.; return np.stack([np.ones_like(x),x,y,x*x,x*y,y*y,x**3,x*x*y,x*y*y,y**3],-1)
q=np.where(tela_m&reg); co=np.linalg.lstsq(base2(q[1][::7].astype(float),q[0][::7].astype(float)),cu[q][::7].astype(float),rcond=None)[0]; base=cu.astype(np.float32).copy(); rr=np.where(P>0); base[rr]=base2(rr[1].astype(float),rr[0].astype(float))@co
rng=np.random.default_rng(3); tela=cu[838:930,600:800].astype(np.float32); tela-=cv2.GaussianBlur(tela,(0,0),6); T=np.tile(np.vstack([np.hstack([tela,tela[:,::-1]]),np.hstack([tela[::-1],tela[::-1,::-1]])]),(12,5,1))[:im.shape[0],:im.shape[1]]
a=cv2.GaussianBlur(P.astype(np.float32)/255,(0,0),3)[:,:,None]; li=(cu*(1-a)+(base+T)*a).clip(0,255).astype(np.uint8); guarda("al_sinprint",li,relieve(li,255-bg))
cv2.imwrite("o/v2.png",np.hstack([ca[70:530,500:920],li[480:940,500:920]]))

# mancha de la barba de Albert (para darle volumen)
im=cv2.imread("fotos/al_ia.jpg"); hh=cv2.cvtColor(im,cv2.COLOR_BGR2HSV).astype(int); g=cv2.cvtColor(im,cv2.COLOR_BGR2GRAY)
z=poligono(im,[(597,340),(602,352),(612,366),(640,384),(650,384),(655,372),(668,364),(700,362),(738,374),(760,364),(790,366),(806,376),(803,392),(812,398),(820,390),(828,372),(833,350),(839,352),(838,385),(828,412),(808,442),(782,472),(750,495),(725,500),(695,495),(665,478),(638,457),(613,430),(598,397),(592,365)])>0
m=((g<112)|((hh[:,:,1]<92)&(g<205)))&~((hh[:,:,1]>140)&(hh[:,:,0]<11))&z; m=cv2.morphologyEx(m.astype(np.uint8),cv2.MORPH_OPEN,np.ones((3,3),np.uint8)); m=cv2.morphologyEx(m,cv2.MORPH_CLOSE,np.ones((5,5),np.uint8)); b=cv2.GaussianBlur(m.astype(np.float32),(0,0),2.2); np.save("o/al_barba.npy",b); cv2.imwrite("o/v3.png",cv2.resize(np.hstack([im[320:520,560:860],(b[320:520,560:860,None]*np.ones(3)*255).astype(np.uint8)]),None,fx=2,fy=2))
