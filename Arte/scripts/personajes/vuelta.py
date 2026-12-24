# piezas del revés: volumen con signo de cada trozo suelto. blender -b X.blend --python vuelta.py
import bpy,numpy as np
for o in sorted((o for o in bpy.data.objects if o.type=="MESH"),key=lambda o:o.name):
    n=len(o.data.vertices); P=np.empty(n*3,np.float32); o.data.vertices.foreach_get("co",P); M=np.array(o.matrix_world); P=P.reshape(-1,3).astype(float)@M[:3,:3].T+M[:3,3]; o.data.calc_loop_triangles(); T=np.empty(len(o.data.loop_triangles)*3,np.int32); o.data.loop_triangles.foreach_get("vertices",T); T=T.reshape(-1,3)
    e=np.concatenate([T[:,[0,1]],T[:,[1,2]]]); lab=np.arange(n)
    while True:      # trozos sueltos
        m=np.minimum(lab[e[:,0]],lab[e[:,1]]); nl=lab.copy(); np.minimum.at(nl,e[:,0],m); np.minimum.at(nl,e[:,1],m); nl=nl[nl]
        if (nl==lab).all(): break
        lab=nl
    c=np.zeros(3); L=lab[T[:,0]]; ids,inv=np.unique(L,return_inverse=True); cen=np.stack([np.bincount(inv,P[T].mean(1)[:,k])/np.bincount(inv) for k in range(3)],1)[inv]; a,b,d=[P[T[:,k]]-cen for k in range(3)]; v=np.bincount(inv,(a*np.cross(b,d)).sum(1)/6); nt=np.bincount(inv); mal=v<0
    print("VUELTA",o.name,"trozos",len(ids),"del reves",int(mal.sum()),"tris del reves",int(nt[mal].sum()),"de",len(T),[ (int(nt[i]),float(v[i].round(7))) for i in np.argsort(v)[:3]])
