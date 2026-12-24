# las letras y los corazones del logo, pasados a rectángulos exactos (así salen nítidos a cualquier resolución)
from PIL import Image; import numpy as np, json
L=np.load("L.npy"); a=np.array(Image.open("logo.png").convert("RGB")).astype(float); d=np.abs(a-np.array([253,248,238.])).max(-1)
def forma(ids,umbral=.5):
    m=np.isin(L,ids); ys,xs=np.nonzero(m); y0,y1,x0,x1=ys.min()-3,ys.max()+4,xs.min()-3,xs.max()+4; z=d[y0:y1,x0:x1]; otra=(L[y0:y1,x0:x1]>0)&~m[y0:y1,x0:x1]
    M=(z>umbral*np.percentile(z,97))&~otra; F=[]
    for r in range(M.shape[0]):
        q=np.flatnonzero(np.diff(np.r_[0,M[r].astype(int),0])); s=[(int(u),int(v)) for u,v in zip(q[::2],q[1::2]) if v-u>=3]; F.append(s)
    G=[]                                                                  # filas seguidas con los mismos tramos (con 2 px de holgura)
    for r,s in enumerate(F):
        if G and len(G[-1][2])==len(s) and all(abs(u-p)<=2 and abs(v-q)<=2 for (u,v),(p,q) in zip(s,G[-1][2])): G[-1][1]=r+1; G[-1][3].append(s)
        else: G.append([r,r+1,s,[s]])
    R=[]; G=[g for g in G if g[2] and g[1]-g[0]>=3]
    for i in range(1,len(G)):                                             # sin rendijas entre un tramo y el siguiente
        if 0<G[i][0]-G[i-1][1]<=6: G[i-1][1]=G[i][0]=(G[i][0]+G[i-1][1]+1)//2
    for p,q,s,T in G:
        t=np.median(np.array(T),0).round().astype(int); R+= [[int(u+x0),int(p+y0),int(v+x0),int(q+y0)] for u,v in t]
    return R
P={"Nueve":[10],"Corazon":[12],"Corazoncito":[4],"L0":[33],"L1":[35],"L2":[37,32],"L3":[34],"L4":[36],"S0":[38],"S1":[39],"S2":[40],"S3":[41],"S4":[42],"S5":[43]}
O={}
for k,v in P.items():
    O[k]=forma(v); print(k,len(O[k]),O[k] if len(O[k])<30 else "")
json.dump(O,open("formas.json","w"))
# comparación con el original
from PIL import ImageDraw
im=Image.new("RGB",(1536,1024),(253,248,238)); g=ImageDraw.Draw(im)
for k,v in O.items():
    for x0,y0,x1,y1 in v: g.rectangle([x0,y0,x1-1,y1-1],fill=(33,25,17) if k[0] in "NL" else (209,88,36))
A=Image.open("logo.png").convert("RGB"); s=Image.new("RGB",(1360,800)); s.paste(A.crop((430,210,1110,610)).resize((680,400)),(0,0)); s.paste(im.crop((430,210,1110,610)),(680,0)); s.paste(A.crop((430,610,1110,860)),(0,400)); s.paste(im.crop((430,610,1110,860)),(680,400)); s.save("formas.png")
