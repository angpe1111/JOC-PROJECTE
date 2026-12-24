# en cada animacion: cuanto bajan las manos, la cadera, la cabeza y lo mas bajo del cuerpo; y cuanto se mete una mano en el tronco. blender -b X_anim.blend --python apoyos.py
import bpy,numpy as np
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE'); sc=bpy.context.scene; PRE="mixamorig:"; H=[b.name for b in rig.data.bones]; R=np.stack([np.linalg.inv(np.array(b.matrix_local)) for b in rig.data.bones]); PP=[];WW=[]
for o in bpy.data.objects:
    if o.type!='MESH' or o.parent!=rig: continue
    P=np.array([o.matrix_world@v.co for v in o.data.vertices]); W=np.zeros((len(P),len(H))); g={x.index:H.index(x.name) for x in o.vertex_groups if x.name in H}
    for v in o.data.vertices:
        for k in v.groups:
            if k.group in g: W[v.index,g[k.group]]=k.weight
    q=np.arange(0,len(P),3); PP.append(P[q]); WW.append(W[q])
P=np.concatenate(PP); W=np.concatenate(WW); W/=np.maximum(W.sum(1,keepdims=True),1e-9); P=np.c_[P,np.ones(len(P))]; m=W.argmax(1); de=lambda *n: np.isin(m,[i for i,h in enumerate(H) if any(k in h for k in n)]); MI,MD,CA,PIE=de("LeftHand"),de("RightHand"),de("Head"),de("Foot","Toe")
for ac in sorted(bpy.data.actions,key=lambda a:a.name):
    rig.animation_data.action=ac
    try: rig.animation_data.action_slot=ac.slots[0]
    except Exception: pass
    f0,f1=ac.frame_range; T=[]
    for f in range(int(f0),int(f1)+1,2):
        sc.frame_set(f); M=np.stack([np.array(rig.pose.bones[h].matrix) for h in H])@R; Q=np.einsum('vb,bij,vj->vi',W,M,P,optimize=True)[:,2]; T.append((Q[MI].min(),Q[MD].min(),Q[CA].min(),Q[PIE].min(),Q.min(),rig.pose.bones[PRE+"Hips"].matrix.translation.z))
    T=np.array(T); print("APOYO %-20s mano i %.2f  mano d %.2f  cabeza %.2f  pie %.2f  todo %.3f  cadera %.2f-%.2f"%(ac.name,T[:,0].min(),T[:,1].min(),T[:,2].min(),T[:,3].min(),T[:,4].min(),T[:,5].min(),T[:,5].max()))
