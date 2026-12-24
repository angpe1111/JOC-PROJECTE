# dibuja sobre el boceto por donde pasan las tiras de tela
import cv2,sys; from pintura import *
for n,arch,liso in(("Albert","fotos/al_ia.jpg","al_im"),):
    im=np.load(AQ+liso+".npy")[:,:,::-1].astype(np.uint8).copy(); P=globals()[n]
    for F,c in((P.MAN,(0,255,255)),(P.ANT,(255,255,0)),(P.PAN,(0,255,0))):
        t=np.linspace(F.t[0],F.t[-1],60)
        for l in(-.94,.94): cv2.polylines(im,[F(t,np.full(60,l)).astype(np.int32).reshape(-1,1,2)],False,c,1)
        for k in F.t: a=F(np.array([k,k]),np.array([-.94,.94])).astype(int); cv2.line(im,tuple(map(int,a[0])),tuple(map(int,a[1])),c,1)
    for L,c in((P.XL,(255,0,255)),(P.XZ,(255,0,0)),(P.XR,(255,0,255))): cv2.polylines(im,[np.array([(x,y) for y,x in L],np.int32).reshape(-1,1,2)],False,c,1)
    for z,y in P.TY: cv2.line(im,(520,int(y)),(880,int(y)),(180,180,180),1); cv2.putText(im,"%.2f"%z,(885,int(y)+4),0,.45,(0,0,0),1)
    cv2.imwrite("o/tir1.png",im[470:1130,380:1000]); cv2.imwrite("o/tir2.png",im[1040:1700,380:1000])
