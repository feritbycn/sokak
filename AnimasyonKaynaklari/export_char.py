"""python3 export_char.py Takim_klasoru Karakter : FBX (LOD0-3) + palet doku + malzeme json"""
import sys,os,json,glob; sys.path.insert(0,'/home/claude/tools')
import bpy,bmesh,numpy as np,rig
from PIL import Image
from mathutils import Vector
team,ch=sys.argv[1],sys.argv[2]; A='/home/claude/unity/Assets/Characters'
MD=f'{A}/Models/{team}'; PD=f'{A}/Textures/Palettes'; RD='/home/claude/work/render'; [os.makedirs(d,exist_ok=True) for d in(MD,PD,RD)]
rig.reset(); arm,mesh=rig.load(f'/home/claude/src_zip/{team}/{ch}.fbx'); J,info=rig.upgrade(arm,mesh)
arm.name='Armature'; arm.data.name='Armature'; me=mesh.data
src_tris=sum(len(p.vertices)-2 for p in me.polygons)
n=len(me.vertices); par=list(range(n))
def f(a):
    while par[a]!=a: par[a]=par[par[a]];a=par[a]
    return a
for e in me.edges: par[f(e.vertices[0])]=f(e.vertices[1])
vi=np.array([f(i) for i in range(n)]); co=np.array([mesh.matrix_world@v.co for v in me.vertices]); gn=[g.name for g in mesh.vertex_groups]
dom=np.array([gn[max(v.groups,key=lambda g:g.weight).group] for v in me.vertices])
hexs=[m.name.split('.')[0] for m in me.materials]; pi=np.array([p.material_index for p in me.polygons]); pv=np.array([vi[p.vertices[0]] for p in me.polygons])
I={}
for k in np.unique(vi):
    q=vi==k; u,c=np.unique(dom[q],return_counts=True); ms=np.unique(pi[pv==k]); mn,mx=co[q].min(0),co[q].max(0)
    I[k]=dict(n=int(q.sum()),d=u[c.argmax()],m=int(ms[0]) if len(ms) else 0,mn=mn,mx=mx,diag=float(np.linalg.norm(mx-mn)))
heads=[v for v in I.values() if v['d']=='Head']; face=max([v for v in heads if v['n']==168] or heads,key=lambda v:v['diag']); skin=face['m']
torso=max([v for v in I.values() if v['d'] in('Chest','Spine')],key=lambda v:v['diag'])['m']; cloth={v['m'] for v in I.values() if v['d'] not in('Head',) and 'Foot' not in v['d'] and v['m']!=skin}
def lum(h): r,g,b=[int(h[i:i+2],16) for i in(0,2,4)]; return .3*r+.59*g+.11*b
def cat(v):
    if v['m']==skin: return 'Skin'
    if 'Foot' in v['d'] or 'Toes' in v['d']: return 'Shoe'
    if v['d']=='Head':
        if v['diag']>.22 or (v['n']>=100 and v['mx'][2]>face['mx'][2]-.03): return 'Fabric' if v['m'] in cloth else 'Hair'
        if v['diag']>.13 and v['mn'][2]<face['mn'][2]+.12 and v['m'] not in cloth and v['n']>=60: return 'Hair'
        return 'Plain'
    if v['diag']<.05: return 'Plain'
    return 'Fabric'
for v in I.values(): v['c']=cat(v)
keys=sorted({(v['c'],hexs[v['m']]) for v in I.values()}); ix={k:i for i,k in enumerate(keys)}
me.materials.clear()
def s2l(c): c=c/255; return c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4
SM=dict(Fabric=.25,Skin=.42,Hair=.45,Shoe=.5,Plain=.7)
def mk(c,h):
    m=bpy.data.materials.new(f'{c}_{h}'); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*[s2l(int(h[i:i+2],16)) for i in(0,2,4)],1); b.inputs['Roughness'].default_value=1-SM[c]; return m
for c,h in keys: me.materials.append(mk(c,h))
for p,k in zip(me.polygons,pv): p.material_index=ix[(I[k]['c'],hexs[I[k]['m']])]; p.use_smooth=True
# --- palet (LOD1-3: tek malzeme, tek cizim)
NP=8; pal=np.zeros((32,32,3),np.uint8); ms=np.zeros((32,32,4),np.uint8)
for i,(c,h) in enumerate(keys):
    r,q=divmod(i,NP); pal[31-(r*4+3):32-r*4,q*4:q*4+4]=[int(h[j:j+2],16) for j in(0,2,4)]; ms[31-(r*4+3):32-r*4,q*4:q*4+4]=[0,255,0,int(SM[c]*255)]
Image.fromarray(pal).save(f'{PD}/{ch}_Palette.png'); Image.fromarray(ms).save(f'{PD}/{ch}_PaletteMask.png')
at=me.attributes.new('isl','INT','POINT'); at.data.foreach_set('value',vi.astype(np.int32))
def dup(name):
    o=mesh.copy(); o.data=me.copy(); o.name=name; o.data.name=name; bpy.context.collection.objects.link(o); return o
def active(o):
    for q in bpy.context.selected_objects: q.select_set(False)
    o.select_set(True); bpy.context.view_layer.objects.active=o
def apply(o,m): active(o); bpy.context.view_layer.objects.active=o; o.modifiers.move(o.modifiers.find(m.name),0); bpy.ops.object.modifier_apply(modifier=m.name)
base=ch
L0=dup(base+'_LOD0'); L1=dup(base+'_LOD1'); L2=dup(base+'_LOD2'); L3=dup(base+'_LOD3')
# LOD0: buyuk parcalari pürüzsüz bol
bm=bmesh.new(); bm.from_mesh(L0.data); bm.verts.ensure_lookup_table(); big={k for k,v in I.items() if v['diag']>.20 and v['n']>32}
sm=L0.vertex_groups.new(name='_keep')
bm.free()
part=dup('tmpbig')
def keep(o,sel):
    b=bmesh.new(); b.from_mesh(o.data); b.verts.ensure_lookup_table(); bmesh.ops.delete(b,geom=[v for v in b.verts if (vi[v.index] in big)!=sel],context='VERTS'); b.to_mesh(o.data); b.free()
keep(part,True); keep(L0,False); L0.vertex_groups.remove(L0.vertex_groups['_keep'])
mod=part.modifiers.new('s','SUBSURF'); mod.levels=1; apply(part,mod)
# --- forma dikisleri: bant halkalarinin ustune iplik geometrisi
th='Plain_e9e4da'; vs=[];fs=[];wg=[]
W={g.index:g.name for g in mesh.vertex_groups}
def sew(v,k):
    q=np.nonzero(vi==k)[0]; p=co[q]; c=p.mean(0); u,s,vt=np.linalg.svd(p-c,full_matrices=False); nx=vt[2]; 
    if s[2]/s[0]>.35: return
    a1,a2=vt[0],vt[1]; d=p-c; ang=np.arctan2(d@a2,d@a1); rad=np.hypot(d@a1,d@a2); hgt=d@nx
    o=np.argsort(ang); g_=[o[i:i+2] for i in range(0,len(o),2)]
    P=[max(e,key=lambda i:rad[i]) for e in g_]; P=[c+(p[i]-c)-nx*((p[i]-c)@nx) for i in P]; J_=[q[max(e,key=lambda i:rad[i])] for e in g_]; m=len(P)
    for i in range(m):
        A_,B_=P[i],P[(i+1)%m]; 
        if np.linalg.norm(B_-A_)<1e-4: continue
        tg=(B_-A_)/np.linalg.norm(B_-A_); rd=np.cross(tg,nx); rd=rd if rd@((A_+B_)/2-c)>0 else -rd
        for t in(1/6,.5,5/6):
            cc=A_+(B_-A_)*t+rd*.0004; Ld=np.linalg.norm(B_-A_)/3*.33; r=.0011; b0=len(vs)
            for s_ in(-1,1):
                e=cc+tg*Ld*s_; vs.extend([e+rd*r,e+nx*r,e-rd*r*.5,e-nx*r])
            for a in range(4): b=(a+1)%4; fs.append((b0+a,b0+b,b0+4+b,b0+4+a))
            fs.append((b0+3,b0+2,b0+1,b0)); fs.append((b0+4,b0+5,b0+6,b0+7)); wg.extend([J_[i] if t<.5 else J_[(i+1)%m]]*8)
for k,v in I.items():
    if v['n']==32 and v['c']=='Fabric' and v['d']!='Head' and v['diag']>.10: sew(v,k)
parts=[part]
if vs:
    sme=bpy.data.meshes.new('sew'); inv=mesh.matrix_world.inverted(); sme.from_pydata([inv@Vector(p) for p in vs],[],fs); so=bpy.data.objects.new('sew',sme); bpy.context.collection.objects.link(so); so.matrix_world=mesh.matrix_world
    sme.materials.append(mk('Plain','e9e4da'))
    for g in mesh.vertex_groups: so.vertex_groups.new(name=g.name)
    for i,s in enumerate(wg):
        for g in me.vertices[s].groups: so.vertex_groups[W[g.group]].add([i],g.weight,'REPLACE')
    for p in sme.polygons: p.use_smooth=True
    parts.append(so)
active(L0); [p.select_set(True) for p in parts]; bpy.context.view_layer.objects.active=L0; bpy.ops.object.join()
# UV: LOD0 metre olcekli kup izdusum
if not L0.data.uv_layers: L0.data.uv_layers.new(name='UVMap')
active(L0); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.uv.cube_project(cube_size=1.0,scale_to_bounds=False); bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.vertex_group_limit_total(limit=4); bpy.ops.object.vertex_group_normalize_all(lock_active=False)
pm=bpy.data.materials.new(f'{ch}_Palette'); pm.use_nodes=True; it=pm.node_tree.nodes.new('ShaderNodeTexImage'); it.image=bpy.data.images.load(f'{PD}/{ch}_Palette.png'); it.interpolation='Closest'; pm.node_tree.links.new(it.outputs[0],pm.node_tree.nodes['Principled BSDF'].inputs[0])
# uzak LOD: corap/pantolon altinda kalan ten yuzeyini sil (z-catismasi olmasin)
for sd in('Left','Right'):
    sk=[k for k,v in I.items() if v['c']=='Skin' and v['d'].startswith(sd) and 'Leg' in v['d']]; so_=[v for v in I.values() if v['c']=='Fabric' and v['d']==sd+'LowerLeg' and v['n']>32]
    if sk and so_:
        top=max(v['mx'][2] for v in so_)-.03
        for o in(L2,L3):
            b=bmesh.new(); b.from_mesh(o.data); b.verts.ensure_lookup_table(); lay=b.verts.layers.int.get('isl')
            z0=so_[0]['mn'][2]
            dl=[f_ for f_ in b.faces if all((lay and v_[lay] in sk) and (o.matrix_world@v_.co).z<top for v_ in f_.verts)]
            bmesh.ops.delete(b,geom=dl,context='FACES'); b.to_mesh(o.data); b.free()
for o,r in((L1,None),(L2,.46),(L3,.17)):
    if r: m=o.modifiers.new('d','DECIMATE'); m.ratio=r; apply(o,m)
    d=o.data; uv=d.uv_layers.new(name='UVMap')
    for p in d.polygons:
        r_,q=divmod(p.material_index,NP)
        for l in p.loop_indices: uv.data[l].uv=((q*4+2)/32,(r_*4+2)/32)
    d.materials.clear(); d.materials.append(pm)
    for p in d.polygons: p.material_index=0; p.use_smooth=True
    active(o); bpy.ops.object.vertex_group_limit_total(limit=4); bpy.ops.object.vertex_group_normalize_all(lock_active=False)
bpy.data.objects.remove(mesh)
tri=lambda o: sum(len(p.vertices)-2 for p in o.data.polygons); T=[tri(o) for o in(L0,L1,L2,L3)]
[o.data.attributes.remove(o.data.attributes['isl']) for o in(L0,L1,L2,L3) if 'isl' in o.data.attributes]
bad=sum(1 for o in(L0,L1,L2,L3) for v in o.data.vertices if not v.groups or abs(sum(g.weight for g in v.groups)-1)>1e-3)
for q in bpy.context.selected_objects: q.select_set(False)
for o in(arm,L0,L1,L2,L3): o.select_set(True)
bpy.context.scene.unit_settings.scale_length=1
out=f'{MD}/{ch}.fbx'
bpy.ops.export_scene.fbx(filepath=out,use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',mesh_smooth_type='OFF',use_armature_deform_only=False,use_tspace=False,path_mode='STRIP')
g=lambda a,b: float(np.linalg.norm(J[a]-J[b]))
leg=g('RightUpperLeg','RightLowerLeg')+g('RightLowerLeg','RightFoot')+float(J['RightFoot'][2])
json.dump(dict(team=team,id=ch,tris=T,src=src_tris,bad=bad,mats=[list(k) for k in keys],legHeight=leg,height=float(max(v['mx'][2] for v in I.values())),shoulder=float(J['LeftUpperArm'][0]),kb=os.path.getsize(out)//1024,bones=len(arm.data.bones)),open(f'/home/claude/work/render/{ch}.json','w'))
bpy.ops.wm.save_as_mainfile(filepath=f'/home/claude/work/render/{ch}.blend')
print('OK',ch,T,'kotu',bad,os.path.getsize(out)//1024,'KB',[c+h for c,h in keys])
