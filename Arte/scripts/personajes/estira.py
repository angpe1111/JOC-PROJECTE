# Mide cuanto se estira la malla en todas las animaciones: aristas que crecen mucho respecto al reposo
import bpy,numpy as np,sys
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE'); sc=bpy.context.scene; rig.data.pose_position='REST'; bpy.context.view_layer.update(); O=[o for o in bpy.data.objects if o.type=='MESH' and o.parent==rig]
R={b.name:np.array(b.matrix_local) for b in rig.data.bones}; H=[b.name for b in rig.data.bones]; D={}
for o in O:
    P=np.array([o.matrix_world@v.co for v in o.data.vertices]); W=np.zeros((len(P),len(H))); g={x.index:H.index(x.name) for x in o.vertex_groups if x.name in H}
    for v in o.data.vertices:
        for k in v.groups:
            if k.group in g: W[v.index,g[k.group]]=k.weight
    E=np.array(sorted({tuple(sorted(k)) for f in o.data.polygons for k in f.edge_keys})); D[o.name]=(np.c_[P,np.ones(len(P))],W/np.maximum(W.sum(1,keepdims=True),1e-9),E,np.linalg.norm(P[E[:,0]]-P[E[:,1]],axis=1))
rig.data.pose_position='POSE'; Ri=np.stack([np.linalg.inv(R[h]) for h in H]); peor={}; suelo=[]
for ac in bpy.data.actions:
    rig.animation_data.action=ac
    try: rig.animation_data.action_slot=ac.slots[0]
    except Exception: pass
    f0,f1=ac.frame_range; mn=9
    for k in range(7):
        f=int(round(f0+(f1-f0)*k/7)); sc.frame_set(f); T=np.stack([np.array(rig.pose.bones[h].matrix) for h in H])@Ri
        for n,(P,W,E,L) in D.items():
            Q=np.einsum('vb,bij,vj->vi',W,T,P,optimize=True)[:,:3]; r=np.linalg.norm(Q[E[:,0]]-Q[E[:,1]],axis=1)-L; i=int(np.argmax(r)); mn=min(mn,Q[:,2].min())
            if r[i]>peor.get(n,(0,))[0]: peor[n]=(float(r[i]),ac.name,f,P[E[i,0]][:3].round(3).tolist(),int((r>.05).sum()))
    suelo.append((round(float(mn),3),ac.name))
for n,v in sorted(peor.items(),key=lambda x:-x[1][0]): print("EST",n,round(v[0],3),*v[1:])
print("SUELO",sorted(suelo)[:8])
