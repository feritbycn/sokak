import sys; sys.path.insert(0,'/home/claude/tools')
import bpy,glob,numpy as np,pickle,rig,skel,clips3,os,json
from bl import *
from clips import CL
from mathutils import Euler
S=skel.Skel(*pickle.load(open('/home/claude/work/joints.pkl','rb'))['10_Rio'])
names=['Run','Sprint','ShotRight','ShotBicycle','SlideTackle','DiveRight','CelebBackflip','GetUpFront','TiredKnees','Roulette']; B={n:skel.build(S,CL[n]) for n in names}
fs=sorted(glob.glob('/home/claude/unity/Assets/Characters/Models/*/*.fbx')); k,t=int(sys.argv[1]),int(sys.argv[2]); out={}
for f in fs[k::t]:
    ch=os.path.basename(f)[:-4]; rig.reset(); bpy.ops.import_scene.fbx(filepath=f); arm=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]; ms={o.name[-4:]:o for o in bpy.data.objects if o.type=='MESH'}; rt=Retarget(arm,S); r={'lod':len(ms),'kemik':len(arm.data.bones)}; 
    for n in names:
        rt.bake(B[n],n); N=len(B[n]['ts']); mn=9; st=0
        for i in np.linspace(0,N-1,7).round().astype(int):
            bpy.context.scene.frame_set(int(i)+1); dg=bpy.context.evaluated_depsgraph_get(); e=ms['LOD1'].evaluated_get(dg); me=e.data; co=np.empty(len(me.vertices)*3); me.vertices.foreach_get('co',co); co=co.reshape(-1,3); W=np.array(e.matrix_world); z=co@W[2,:3]+W[2,3]; mn=min(mn,z.min())
            if i==0: E=np.array([x.vertices[:] for x in me.edges]); o=ms['LOD1'].data; c0=np.empty(len(o.vertices)*3); o.vertices.foreach_get('co',c0); c0=c0.reshape(-1,3); l0=np.linalg.norm(c0[E[:,0]]-c0[E[:,1]],axis=1)
            l1=np.linalg.norm(co[E[:,0]]-co[E[:,1]],axis=1); st=max(st,(l1-l0).max())
        r[n]=(round(-mn*100,1),round(st*100,1))
    out[ch]=r
json.dump(out,open(f'/home/claude/work/t48_{k}.json','w')); print('ok',len(out))
