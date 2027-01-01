import sys; sys.path.insert(0,'/home/claude/tools')
import bpy,glob,numpy as np,pickle,rig,skel,clips3,bl,os,json
from clips import CL
S=skel.Skel(*pickle.load(open('/home/claude/work/joints.pkl','rb'))['10_Rio']); E=[];bad=[]
for f in sorted(glob.glob('/home/claude/unity/Assets/Animations/*/*.fbx')):
    n=os.path.basename(f)[:-4]; rig.reset(); bpy.ops.import_scene.fbx(filepath=f); a=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]; sc=bpy.context.scene
    act=a.animation_data and a.animation_data.action
    if not act: bad.append((n,'anim yok')); continue
    c=skel.build(S,CL[n]); N=len(c['ts']); fr=act.frame_range; m=0
    if abs((fr[1]-fr[0])/sc.render.fps-c['ts'][-1])>.03: bad.append((n,'sure',tuple(fr),sc.render.fps,c['ts'][-1]))
    for i in (0,N//3,N//2,N-1):
        sc.frame_set(int(round(fr[0]+i*sc.render.fps/c['fps'])))
        for b in('RightFoot','LeftHand','Head','LeftLowerLeg'):
            w=np.array(a.matrix_world@a.pose.bones[b].head); p=c['P'][i][b].copy(); p[:2]-=c['root'][i]; p=skel.rz(c['yaw'][i]*skel.D)@p; m=max(m,np.linalg.norm(w-np.array([-p[0],-p[1],p[2]])))
    E.append(m)
    if m>.02: bad.append((n,round(m,3)))
print('dosya',len(E),'ort hata mm',1000*np.mean(E),'maks mm',1000*np.max(E),'sorunlu',bad[:20],len(bad))
