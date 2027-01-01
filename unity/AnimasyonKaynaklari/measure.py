import sys,pickle,json; sys.path.insert(0,'/home/claude/tools')
import numpy as np,skel,clips3
from clips import CL
S=skel.Skel(*pickle.load(open('/home/claude/work/joints.pkl','rb'))['10_Rio'])
def meas(n):
    c=skel.build(S,CL[n]); ts=c['ts'];N=len(ts);dt=ts[1]-ts[0];o={}
    sl=0;pen=0;kn=180;knmin=180;mx=0;cross=9
    vel=np.array(CL[n].get('vel',(0,0)))
    for a,q in(('Right','r'),('Left','l')):
        st=None;m=0
        for i in range(N):
            R,P=c['R'][i],c['P'][i]
            u=c['C'][q+'f'][i][2];w=c['C'][q+'w'][i][0]; pt=c['C'][q+'fr'][i][0]
            b=P[a+'Foot']+R[a+'Foot']@np.array([0,S.ball,-S.ank]); b=b[:2]+vel*ts[i]
            s=skel.sole(S,R,P,a); pen=min(pen,s)
            x=P[a+'LowerLeg']-P[a+'UpperLeg'];y=P[a+'Foot']-P[a+'LowerLeg']; ang=np.degrees(np.arccos(np.clip(skel.nrm(x)@skel.nrm(y),-1,1)))
            fw=R[a+'UpperLeg'][:,1]; 
            if ang>6 and skel.nrm(y)@fw>.02: o['diz_ters']=max(o.get('diz_ters',0),ang)
            if w>.99 and u<.004 and b is not None and s<.006:
                if st is None: st=b
                m=max(m,np.linalg.norm(b-st)) if pt>-3 else m
                if pt<=-3: st=b
            else: st=None
        sl=max(sl,m)
    for i in range(N): pen=min(pen,skel.clearance(S,c['R'][i],c['P'][i]))
    jv=0
    for b in S.par:
        for i in range(N-1):
            A=c['R'][i][b].T@c['R'][i+1][b]; jv=max(jv,np.degrees(np.arccos(np.clip((np.trace(A)-1)/2,-1,1)))/dt) if 1 else 0
            if jv>2500 and 'hizli' not in o: o['hizli']=(b,round(float(ts[i]),2))
    if c['loop']:
        o['dongu']=round(max(np.degrees(np.arccos(np.clip((np.trace(c['R'][0][b].T@c['R'][-1][b])-1)/2,-1,1))) for b in S.par),1)
    o.update(kayma=round(sl*100,1),batma=round(-pen*100,1),hiz=int(jv),temas=[round(x['gap']*100,1) for x in c['contacts']])
    return o
if __name__=='__main__':
    from multiprocessing import Pool
    L=list(CL)
    with Pool(2) as p: r=dict(zip(L,p.map(meas,L,4)))
    json.dump(r,open('/home/claude/work/measure.json','w'),default=float)
    bad=0
    for n,o in r.items():
        f=[]
        if o['kayma']>2.05 and not CL[n].get('slide') : f.append('kayma %.1fcm'%o['kayma'])
        if o['batma']>1.2: f.append('batma %.1fcm'%o['batma'])
        if 'diz_ters' in o: f.append('DIZ %d'%o['diz_ters'])
        if o['hiz']>2600 and 'Toes' not in o.get('hizli',('',))[0]: f.append('hiz %d %s'%(o['hiz'],o['hizli']))
        if o.get('dongu',0)>2: f.append('dongu %s'%o['dongu'])
        if max(o['temas'] or [0])>2.5: f.append('temas %s'%o['temas'])
        if f: bad+=1; print(n,'|',' | '.join(f))
    print(len(r),'klip, isaretli',bad)
