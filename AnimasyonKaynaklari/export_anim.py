import sys,os,json,pickle; sys.path.insert(0,'/home/claude/tools')
import bpy,numpy as np,rig,skel,clips3
from bl import *
from clips import CL
part,tot=int(sys.argv[1]),int(sys.argv[2]); U='/home/claude/unity/Assets'
S=skel.Skel(*pickle.load(open('/home/claude/work/joints.pkl','rb'))['10_Rio'])
rig.reset(); arm,mesh=rig.load('/home/claude/src_zip/01_Asphalt_Crew/10_Rio.fbx'); rig.upgrade(arm,mesh); arm.name='Armature'; bpy.data.objects.remove(mesh); rt=Retarget(arm,S); sc=bpy.context.scene
for q in bpy.context.selected_objects: q.select_set(False)
arm.select_set(True); bpy.context.view_layer.objects.active=arm
def ex(p,anim): bpy.ops.export_scene.fbx(filepath=p,use_selection=True,object_types={'ARMATURE'},add_leaf_bones=False,bake_anim=anim,bake_anim_use_all_bones=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=False,bake_anim_force_startend_keying=True,bake_anim_step=1,bake_anim_simplify_factor=0.02,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',use_armature_deform_only=False)
if part==0: os.makedirs(U+'/Characters/Rigs',exist_ok=True); ex(U+'/Characters/Rigs/SK_Reference.fbx',False)
r3=lambda v:[round(float(x),4) for x in v]
M=[]
for k,(n,d) in enumerate(CL.items()):
    if k%tot!=part: continue
    c=skel.build(S,d); act,N=rt.bake(c,n,0); sc.render.fps=c['fps']; sc.frame_start=0; sc.frame_end=N-1; sc.name=n
    p=f"{U}/Animations/{d['cat']}"; os.makedirs(p,exist_ok=True); ex(f'{p}/{n}.fbx',True)
    st=max(1,round(c['fps']/30)); idx=list(range(0,N,st)); idx=idx if idx[-1]==N-1 else idx+[N-1]
    cs=[]
    for x in c['contacts']:
        # Unity: x=sag y=yukari z=ileri, klip baslangic uzayi
        b=x['p']; o=x['o'].get('out',(0,0,0)); cs.append(dict(t=round(float(x['t']),4),part=x['part'],x=r3(b)[0],y=r3(b)[2],z=r3(b)[1],ox=float(o[0]),oy=float(o[2]),oz=float(o[1]),hold=bool(x['o'].get('hold')),air=bool(x['o'].get('air'))))
    pl={}
    for q,a in(('r','Right'),('l','Left')):
        on=[bool(c['C'][q+'w'][i][0]>.98 and c['C'][q+'f'][i][2]<.01) for i in range(N)]; w=[];i=0
        while i<N:
            if on[i]:
                j=i
                while j+1<N and on[j+1]: j+=1
                if j>i: w+= [round(float(c['ts'][i]),3),round(float(c['ts'][j]),3)]
                i=j
            i+=1
        pl[q]=w
    v=d.get('vel',(0,0)); sv=d.get('save',{})
    M.append(dict(order=k,name=n,title=d['tr'],category=d['cat'],duration=round(float(c['ts'][-1]),4),fps=c['fps'],frames=N,loop=bool(c['loop']),velX=float(v[0]),velZ=float(v[1]),rootT=[round(float(c['ts'][i]),4) for i in idx],rootX=r3(c['root'][idx,0]),rootZ=r3(c['root'][idx,1]),rootYaw=[round(float(c['yaw'][i]),2) for i in idx],contacts=cs,plantR=pl['r'],plantL=pl['l'],power=float(d.get('power',0)),slide=bool(d.get('slide')),saveReach=float(sv.get('reach',0)),saveHeight=float(sv.get('height',0)),hitTime=float(d.get('hit',-1)),touchPhase=[float(a) for a,_,_ in d.get('touch',[])],touchPart=[b for _,b,_ in d.get('touch',[])]))
    bpy.data.actions.remove(act)
json.dump(M,open(f'/home/claude/work/meta{part}.json','w'),default=float)
json.dump(dict(leg=S.L1+S.L2+S.ank),open('/home/claude/work/ref.json','w'),default=float)
print('bitti',part,len(M))
