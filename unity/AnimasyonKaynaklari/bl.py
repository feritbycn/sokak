import bpy, numpy as np, sys
from mathutils import Matrix,Vector
sys.path.insert(0,'/home/claude/tools')
import rig, skel
Q=np.diag([-1.,-1.,1.])
def align(a,b):
    a=skel.nrm(a);b=skel.nrm(b); v=np.cross(a,b);c=a@b
    K=np.array([[0,-v[2],v[1]],[v[2],0,-v[0]],[-v[1],v[0],0]]); return np.eye(3)+K+K@K/(1+c)
class Retarget:
    """dunya donusu farki ile, oran bagimsiz hedefleme. Kalca: bacak boyu orani."""
    def __init__(s,arm,ref):
        s.arm=arm; b=arm.data.bones; s.mw=np.array(arm.matrix_world.to_3x3()); s.mw/=np.linalg.norm(s.mw[:,0])
        s.J={x.name:np.array(arm.matrix_world@x.head_local) for x in b}
        g=lambda a,c: np.linalg.norm(s.J[a]-s.J[c]); s.scale=(g('RightUpperLeg','RightLowerLeg')+g('RightLowerLeg','RightFoot')+s.J['RightFoot'][2])/(ref.L1+ref.L2+ref.ank)
        s.rest={x.name:np.array((arm.matrix_world@x.matrix_local).to_3x3().normalized()) for x in b}
        ch={}
        for sd in('Left','Right'): ch.update({sd+'UpperArm':sd+'LowerArm',sd+'LowerArm':sd+'Hand',sd+'UpperLeg':sd+'LowerLeg',sd+'LowerLeg':sd+'Foot'})
        s.A={}
        for x in b:
            n=x.name
            if n in ch: s.A[n]=align(s.J[ch[n]]-s.J[n],np.array([0,0,-1.]))
            elif n.endswith(('Hand','Fingers','Thumb')): s.A[n]=s.A[n[:4 if n[0]=='L' else 5]+'LowerArm'] if 0 else None
            else: s.A[n]=np.eye(3)
        for n in s.A:
            if s.A[n] is None: s.A[n]=s.A[('Left' if n[0]=='L' else 'Right')+'LowerArm']
        s.par={x.name:(x.parent.name if x.parent else None) for x in b}; s.hip=s.J['Hips']; s.ref=ref
        s.order=[n for n in rig.ORDER if n in s.rest]
    def frame(s,R,P,root,yaw):
        """-> {kemik: yerel quaternion}, kalca yerel konumu. kok yerinde tutulur (root/yaw cikartilir)"""
        Y=skel.rz(yaw*skel.D); W={'Root':s.rest['Root']}; out={}
        for n in s.order[1:]: W[n]=Q@(Y@R[n])@Q.T@s.A[n]@s.rest[n]
        h=P['Hips']-np.array([root[0],root[1],0]); h=Y@h; h=h*s.scale; h[2]+=s.hip[2]-s.ref.hipH*s.scale; hw=Q@h
        for n in s.order[1:]:
            p=s.par[n]; L0=s.rest[p].T@s.rest[n]; L=W[p].T@W[n]; out[n]=Matrix((L0.T@L).tolist()).to_quaternion()
        return out,Vector((s.rest['Hips'].T@(hw-s.hip)).tolist())
    def bake(s,clip,name,start=1):
        a=bpy.data.actions.new(name); ad=s.arm.animation_data or s.arm.animation_data_create(); ad.action=a
        sl=a.slots.new('OBJECT',s.arm.name); ad.action_slot=sl; st=a.layers.new('L').strips.new(type='KEYFRAME'); cb=st.channelbag(sl,ensure=True)
        n=len(clip['ts']); data={b:np.zeros((n,4)) for b in s.order[1:]}; loc=np.zeros((n,3)); prev={}
        for i in range(n):
            q,l=s.frame(clip['R'][i],clip['P'][i],clip['root'][i],clip['yaw'][i]); loc[i]=l
            for b,x in q.items():
                if b in prev and prev[b].dot(x)<0: x=-x
                prev[b]=x; data[b][i]=x
        def fc(path,k,v):
            f=cb.fcurves.new(path,index=k); f.keyframe_points.add(n); co=np.empty(2*n); co[0::2]=np.arange(n)+start; co[1::2]=v; f.keyframe_points.foreach_set('co',co); f.keyframe_points.foreach_set('interpolation',[1]*n); f.update()
        for b,d in data.items():
            s.arm.pose.bones[b].rotation_mode='QUATERNION'
            for k in range(4): fc(f'pose.bones["{b}"].rotation_quaternion',k,d[:,k])
        for k in range(3): fc('pose.bones["Hips"].location',k,loc[:,k])
        fc('pose.bones["Root"].location',0,np.zeros(n))
        return a,n
