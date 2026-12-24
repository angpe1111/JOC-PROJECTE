# pasa a 3D las lineas del pelo marcadas sobre el boceto (coordenadas del recorte x2.5) -> azimut y angulo polar desde (0,-.03,.30)
import cv2,sys; from cabezas import *; import dibujo
Z={"Clement":((490,140),[(330,125),(430,130),(525,140),(620,130),(700,150),(745,190),(768,250),(745,320),(735,370),(765,420),(790,455),(800,520),(800,600),(790,680)]),
   "Albert":((500,70),[(246,676),(264,723),(305,761),(347,787),(385,786),(288,895),(322,959),(400,1010),(590,1060)])}
im=cv2.imread(dibujo.FOT+"cl_ia.jpg")
for y in(400,404,408,412): print(y,[im[y,x][::-1].tolist() for x in range(700,722,7)],cv2.cvtColor(im[y:y+1,700:722:7],cv2.COLOR_BGR2HSV)[0].tolist())
for n,(o,L) in Z.items():
    if len(sys.argv)>1 and n not in sys.argv: continue
    C=Cabeza(n); D=dibujo.Dibujo(n,C); x=D.x; R=rot(ey=x[2])@rot(ex=x[1])@rot(ez=-x[0]); v=R.T@V(0,1,0); print(n,"err max",np.abs(D.err).max().round(1),"yaw",round(float(x[0]),1))
    for (a,b) in L:
        t=np.array([o[0]+a/2.5,o[1]+b/2.5]); p=np.array([0,-.5,.4],F4); d=V(0,-.6,0)
        # punto de la superficie cuyo pixel es t (Newton en el plano + marcha)
        q=np.array([(t[0]-x[4])/x[3],0,(x[5]-t[1])/x[3]]); q=R.T@V(q[0],-.7,q[2]); q=q.astype(F4)
        for k in range(6):
            r=q.copy()
            for _ in range(60): r=r+v*float(np.clip(C.piel(r[None],False)[0],-.02,.04))*.9
            e=(D.px(r[None])[0][0]-t)/x[3]; q=q-(R.T@V(e[0],0,-e[1])).astype(F4)
        w=r-V(0,-.03,.30); print("  ",(a,b),r.round(3),"az %.0f pol %.0f"%(np.degrees(np.arctan2(abs(w[0]),-w[1])),np.degrees(np.arccos(w[2]/norma(w)))), "f %.3f"%float(C.piel(r[None],False)[0]))
