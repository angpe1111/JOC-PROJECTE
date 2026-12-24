# mira qué piezas sueltas hay en el logo (componentes conexas de tinta y naranja)
from PIL import Image; import numpy as np
def etiqueta(m):
    # componentes conexas (8 vecinos) por inundación con pila; el logo es pequeño
    H,W=m.shape; L=np.zeros((H,W),int); n=0
    for y0,x0 in zip(*np.nonzero(m)):
        if L[y0,x0]: continue
        n+=1; L[y0,x0]=n; P=[(y0,x0)]
        while P:
            y,x=P.pop()
            for v in range(max(0,y-1),min(H,y+2)):
                for u in range(max(0,x-1),min(W,x+2)):
                    if m[v,u] and not L[v,u]: L[v,u]=n; P.append((v,u))
    return L,n
if __name__=="__main__":
    a=np.array(Image.open("logo.png").convert("RGB")).astype(float); fondo=np.array([253,248,238.]); d=np.abs(a-fondo).max(-1); m=d>70
    L,n=etiqueta(m); np.save("L.npy",L); naranja=(a[...,0]-a[...,2])>90; S=np.bincount(L.ravel())
    for i in np.argsort(-S)[1:62]:
        ys,xs=np.nonzero(L==i); print(i,"x",xs.min(),xs.max()+1,"y",ys.min(),ys.max()+1,"px",S[i],"nar %.2f"%naranja[L==i].mean(),a[L==i].mean(0).round(0).astype(int))
    print("total",n)
