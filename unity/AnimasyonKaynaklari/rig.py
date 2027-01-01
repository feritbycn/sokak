"""19 kemik -> 26 kemik (Root, Toes, Fingers, Thumb) + yeniden hesaplanan eklem agirliklari."""
import bpy, numpy as np
from mathutils import Vector
def ss(x): x=np.clip(x,0,1); return x*x*(3-2*x)
ORDER=['Root','Hips','Spine','Chest','Neck','Head']+[s+b for s in('Left','Right') for b in('Shoulder','UpperArm','LowerArm','Hand','Fingers','Thumb','UpperLeg','LowerLeg','Foot','Toes')]
def reset(): bpy.ops.wm.read_factory_settings(use_empty=True)
def load(path):
    before=set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path,use_anim=False)
    new=[o for o in bpy.data.objects if o not in before]
    arm=[o for o in new if o.type=='ARMATURE'][0]; mesh=[o for o in new if o.type=='MESH'][0]
    return arm,mesh
def upgrade(arm,mesh):
    me=mesh.data; n=len(me.vertices)
    bpy.context.view_layer.update()
    mw=mesh.matrix_world; 
    co=np.array([mw@v.co for v in me.vertices])
    names=[g.name for g in mesh.vertex_groups]
    dom=[]
    for v in me.vertices:
        g=max(v.groups,key=lambda g:g.weight); dom.append(names[g.group])
    dom=np.array(dom)
    J={b.name:np.array(arm.matrix_world@b.head_local) for b in arm.data.bones}
    # --- el/ayak olculeri
    bpy.context.view_layer.objects.active=arm; arm.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT'); eb=arm.data.edit_bones
    inv=arm.matrix_world.inverted()
    def P(p): return inv@Vector(p)
    r=eb.new('Root'); r.head=P((0,0,0)); r.tail=P((0,0,.2)); eb['Hips'].parent=r; eb['Hips'].use_connect=False
    info={}
    for s,sg in(('Left',1),('Right',-1)):
        ft=co[dom==s+'Foot']; A=J[s+'Foot']
        toe=ft[:,1].min(); heel=ft[:,1].max(); cx=(ft[:,0].min()+ft[:,0].max())/2
        by=toe+(heel-toe)*.30
        f=eb[s+'Foot']; f.tail=P((A[0],by,.035))
        t=eb.new(s+'Toes'); t.head=P((A[0],by,.035)); t.tail=P((A[0],toe,.035)); t.parent=f
        # el
        hd=co[dom==s+'Hand']; H=J[s+'Hand']; E=J[s+'LowerArm']; d=(H-E)/np.linalg.norm(H-E)
        sp=(hd-H)@d; L=sp.max()
        hb=eb[s+'Hand']; mid=H+d*L*.5; hb.tail=P(mid)
        g=eb.new(s+'Fingers'); g.head=P(mid); g.tail=P(H+d*L); g.parent=hb
        th=hd[:,1]<(H[1]-.045) if False else None
        info[s]=dict(d=d,L=L,by=by,toe=toe,heel=heel,H=H)
    # basparmak: eldeki ayri ada
    par=list(range(n))
    def fnd(a):
        while par[a]!=a: par[a]=par[par[a]]; a=par[a]
        return a
    for e in me.edges: par[fnd(e.vertices[0])]=fnd(e.vertices[1])
    isl=np.array([fnd(i) for i in range(n)])
    thumb={}
    for s in('Left','Right'):
        ids=[i for i in np.unique(isl[dom==s+'Hand'])]
        ids=[i for i in ids if (isl==i).sum()>=60]
        ids.sort(key=lambda i: np.ptp(co[isl==i],axis=0).prod())
        H=info[s]['H']; hb=eb[s+'Hand']
        b=eb.new(s+'Thumb'); b.parent=hb
        if len(ids)>1:
            c=co[isl==ids[0]]; ctr=c.mean(0); dd=info[s]['d']; thumb[s]=isl==ids[0]
        else: ctr=H+info[s]['d']*.04+np.array([0,-.05,0]); dd=info[s]['d']; thumb[s]=np.zeros(n,bool)
        b.head=P(ctr-dd*.045); b.tail=P(ctr+dd*.045)
    for b in eb: b.use_connect=False
    for b in eb: b.roll=0
    bpy.ops.object.mode_set(mode='OBJECT')
    J2={b.name:np.array(arm.matrix_world@b.head_local) for b in arm.data.bones}
    W={k:np.zeros(n) for k in ORDER}
    z=co[:,2]
    for k in('Head','Neck'): W[k][dom==k]=1
    nk=dom=='Neck'; hi=ss((z-J['Neck'][2]-.03)/.09); W['Head'][nk]=.6*hi[nk]; lo=ss((J['Neck'][2]+.03-z)/.05); W['Chest'][nk]=.5*lo[nk]*(1-hi[nk]); W['Neck'][nk]=1-W['Head'][nk]-W['Chest'][nk]
    m=(dom=='Spine')|(dom=='Chest')
    hW=ss((J['Spine'][2]+.05-z)/.13)*.85; cW=ss((z-(J['Chest'][2]-.08))/.16)
    W['Hips'][m]=hW[m]; W['Chest'][m]=(cW*(1-hW))[m]; W['Spine'][m]=((1-cW)*(1-hW))[m]
    m=dom=='Hips'; side=np.where(co[:,0]>0,'Left','Right')
    lg=ss((J['LeftUpperLeg'][2]-z)/.12)*ss((np.abs(co[:,0])-.02)/.08)*.45
    sp=ss((z-J['Spine'][2]+.02)/.06)*.15
    W['Hips'][m]=(1-lg-sp)[m]; W['Spine'][m]=sp[m]
    for s in('Left','Right'): q=m&(side==s); W[s+'UpperLeg'][q]=lg[q]
    for s in('Left','Right'):
        H,K,A=J[s+'UpperLeg'],J[s+'LowerLeg'],J[s+'Foot']
        m=np.isin(dom,[s+'UpperLeg',s+'LowerLeg'])
        kn=ss((K[2]+.075-z)/.15); an=ss((A[2]+.055-z)/.09)*.7; hp=ss((z-(H[2]-.11))/.15)*.62
        W[s+'Foot'][m]=an[m]; W[s+'LowerLeg'][m]=(kn*(1-an))[m]; W['Hips'][m]+=((1-kn)*hp)[m]; W[s+'UpperLeg'][m]+=((1-kn)*(1-hp))[m]
        m=dom==s+'Foot'; I=info[s]; tw=ss((I['by']+.02-co[:,1])/.045)
        W[s+'Toes'][m]=tw[m]; W[s+'Foot'][m]=1-tw[m]
        S,E,Hn=J[s+'UpperArm'],J[s+'LowerArm'],J[s+'Hand']
        d1=(E-S)/np.linalg.norm(E-S); L1=np.linalg.norm(E-S); d2=I['d']
        m=np.isin(dom,[s+'UpperArm',s+'LowerArm',s+'Shoulder'])
        a=(co-S)@d1; sh=(1-ss((a+.05)/.13))*.75; el=ss((((co-E)@d1+(co-E)@d2)/2+.06)/.12); wr=ss(((co-Hn)@d2+.035)/.07)*el
        W[s+'Hand'][m]=(wr*.8)[m]; W[s+'LowerArm'][m]=(el*(1-wr*.8))[m]; W[s+'Shoulder'][m]=((1-el)*sh)[m]; W[s+'UpperArm'][m]=((1-el)*(1-sh))[m]
        m=dom==s+'Hand'; t=(co-Hn)@d2; fg=ss((t-I['L']*.38)/(I['L']*.3))
        W[s+'Fingers'][m]=fg[m]; W[s+'Hand'][m]=1-fg[m]
        q=thumb[s]; tb=ss(((co-J2[s+'Thumb'])@d2+.01)/.05)
        for k in('Fingers','Hand'): W[s+k][q]=0
        W[s+'Thumb'][q]=tb[q]; W[s+'Hand'][q]=1-tb[q]
    tot=sum(W.values()); assert abs(tot-1).max()<1e-6,(tot.min(),tot.max())
    mesh.vertex_groups.clear()
    for k in ORDER[1:]:
        g=mesh.vertex_groups.new(name=k); w=W[k]
        for i in np.nonzero(w>1e-3)[0]: g.add([int(i)],float(w[i]),'REPLACE')
    return J2,info
