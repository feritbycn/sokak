"""Hareket motoru: (r=sag, f=ileri, u=yukari) metre. IK'li iskelet cozucu, zemin/ayak kilidi, top temasi."""
import numpy as np
from scipy.interpolate import PchipInterpolator, CubicSpline
from scipy.ndimage import gaussian_filter1d, maximum_filter1d
D=np.pi/180
def rx(a): c,s=np.cos(a),np.sin(a); return np.array([[1,0,0],[0,c,-s],[0,s,c]])
def ry(a): c,s=np.cos(a),np.sin(a); return np.array([[c,0,s],[0,1,0],[-s,0,c]])
def rz(a): c,s=np.cos(a),np.sin(a); return np.array([[c,-s,0],[s,c,0],[0,0,1]])
def eul(p,r,y): return rz(-y*D)@rx(-p*D)@ry(r*D)
def nrm(v): return v/max(1e-9,np.linalg.norm(v))
def frm(z,x):  # z: asagi yon -> -u ; x: one bakis ipucu (f)
    u=-nrm(z); f=x-u*(x@u); f=nrm(f); r=np.cross(f,u); return np.stack([r,f,u],1)
class Skel:
    def __init__(s,J,info):
        q=lambda v: np.array([-v[0],-v[1],v[2]])
        s.J={k:q(v) for k,v in J.items()}; s.hipH=s.J['Hips'][2]
        s.par={'Hips':None,'Spine':'Hips','Chest':'Spine','Neck':'Chest','Head':'Neck'}
        for a in('Left','Right'):
            s.par.update({a+'Shoulder':'Chest',a+'UpperArm':a+'Shoulder',a+'LowerArm':a+'UpperArm',a+'Hand':a+'LowerArm',a+'Fingers':a+'Hand',a+'Thumb':a+'Hand',a+'UpperLeg':'Hips',a+'LowerLeg':a+'UpperLeg',a+'Foot':a+'LowerLeg',a+'Toes':a+'Foot'})
        g=lambda a,b: np.linalg.norm(s.J[a]-s.J[b])
        s.L1=g('RightUpperLeg','RightLowerLeg'); s.L2=g('RightLowerLeg','RightFoot'); s.A1=g('RightUpperArm','RightLowerArm'); s.A2=g('RightLowerArm','RightHand')
        s.ank=s.J['RightFoot'][2]; s.ball=abs(info['Right']['by']-J['RightFoot'][1]); s.heel=abs(info['Right']['heel']-J['RightFoot'][1]); s.toe=abs(info['Right']['toe']-J['RightFoot'][1])
        s.off={k:(s.J[k]-s.J[p] if p else s.J[k]) for k,p in s.par.items()}
# varsayilan kanallar
DEF=dict(hp=(0,0,-.03),hr=(0,0,0),yw=(0,),sp=(4,0,0),hd=(0,0,0),
 rf=(.14,0,0),lf=(-.14,0,0),rfr=(0,0,8),lfr=(0,0,-8),rw=(1,),lw=(1,),rl=(0,5,10,0),ll=(0,5,10,0),rkn=(0,),lkn=(0,),
 ra=(8,16,15,22),la=(8,16,15,22),rhw=(0,),lhw=(0,),rh=(.3,.3,1),lh=(-.3,.3,1),fist=(.35,),g=(0,),sh=(0,0))
def sample(keys,ts,loop,dur):
    """keys: [(t,{kanal:deger})]; kanal degeri belirtilmedigi anahtarlarda atlanir."""
    out={}
    for c,d in DEF.items():
        T=[];V=[]
        for t,p in keys:
            if c in p:
                v=p[c]; v=(v,) if np.isscalar(v) else v
                T.append(t);V.append(np.array(v,float))
        if not T: out[c]=np.tile(np.array(d,float),(len(ts),1)); continue
        V=np.array(V);T=np.array(T,float)
        if loop:
            if T[0]>1e-6 or abs(T[-1]-dur)>1e-6:
                if abs(T[-1]-dur)>1e-6: T=np.append(T,T[0]+dur);V=np.vstack([V,V[0]])
            if len(T)==2 and np.allclose(V[0],V[1]): out[c]=np.tile(V[0],(len(ts),1)); continue
            V[-1]=V[0]; T3=np.concatenate([T[:-1]-dur,T[:-1],T+dur]);V3=np.vstack([V[:-1],V[:-1],V]); out[c]=PchipInterpolator(T3,V3)(ts)
        elif len(T)==1: out[c]=np.tile(V[0],(len(ts),1))
        else: out[c]=PchipInterpolator(T,V)(np.clip(ts,T[0],T[-1]))
    return out
def align(a,b):
    v=np.cross(a,b);c=max(a@b,-.9999); K=np.array([[0,-v[2],v[1]],[v[2],0,-v[0]],[-v[1],v[0],0]]); return np.eye(3)+K+K@K/(1+c)
def ik(a,t,l1,l2,pole):
    d=t-a; L=np.linalg.norm(d); L=max(L,abs(l1-l2)+1e-3); M=min(L,(l1+l2)*.9985); n=nrm(d)
    c=(l1*l1+M*M-l2*l2)/(2*l1*M); s_=np.sqrt(max(0,1-c*c)); p=nrm(pole-n*(pole@n))
    k=a+n*c*l1+p*s_*l1; return k,a+n*M
RAD={'Hips':.135,'Spine':.13,'Chest':.135,'RightLowerLeg':.075,'LeftLowerLeg':.075,'RightUpperArm':.12,'LeftUpperArm':.12,'RightLowerArm':.055,'LeftLowerArm':.055,'RightHand':.06,'LeftHand':.06,'RightFoot':.07,'LeftFoot':.07}
def solve(S,C,i,drop=0.,lift=0.):
    """tek kare -> dunya donusleri R[b], konumlar P[b] (r,f,u)"""
    g=lambda c:C[c][i]
    R={};P={}
    Y=rz(-g('yw')[0]*D); hp=g('hp'); P['Hips']=np.array([hp[0],hp[1],S.hipH+hp[2]-drop+lift]); R['Hips']=Y@eul(*g('hr'))
    sp=g('sp'); R['Spine']=R['Hips']@eul(*(sp*.45)); R['Chest']=R['Spine']@eul(*(sp*.55)); h=g('hd'); R['Neck']=R['Chest']@eul(*(h*.4)); R['Head']=R['Neck']@eul(*(h*.6))
    def pos(b): p=S.par[b]; P[b]=P[p]+R[p]@S.off[b]
    for b in('Spine','Chest','Neck','Head'): pos(b)
    for a,sg,q in(('Right',1,'r'),('Left',-1,'l')):
        # bacak
        U,K,F,T=[a+x for x in('UpperLeg','LowerLeg','Foot','Toes')]
        pos(U); fl,ab,kn,an=g(q+'l'); tR=R['Hips']@ry(-sg*ab*D)@rx(fl*D); kR=tR@rx(-kn*D)
        kF=P[U]+tR@np.array([0,0,-S.L1]); aF=kF+kR@np.array([0,0,-S.L2]); fF=kR@rx(-an*D)
        w=np.clip(g(q+'w')[0],0,1); pt,rl,yw=g(q+'fr'); 
        fI=Y@eul(pt,rl*sg,yw); p=g(q+'f'); piv=np.array([0,S.ball,-S.ank]) if pt>0 else np.array([0,-S.heel*.8,-S.ank])
        k_=min(1,abs(pt)/12); base=np.array([p[0],p[1],p[2]+S.ank]); flat=eul(0,rl*sg,yw); base=base+np.array([0,0,.035*(1-np.cos(np.clip(pt,0,90)*D))])
        aI=base+(Y@flat@piv*1-fI@piv)*k_ + 0*base
        ank=aI*w+aF*(1-w)
        poleI=Y@rz(-yw*.6*D)@rz(-sg*g(q+'kn')[0]*D)@np.array([0,1,.15]); hf=R['Hips']@np.array([0,1,0]); poleI=nrm(poleI+.35*hf) ; poleF=tR@np.array([0,1,0])
        k,ank=ik(P[U],ank,S.L1,S.L2,nrm(poleI*w+poleF*(1-w)+1e-6))
        x=k-P[U]; yv=ank-k; fw=nrm(poleI*w+poleF*(1-w)+1e-6)
        xn=nrm(x); pr=-(nrm(yv)-xn*(xn@nrm(yv))); q0=fw-xn*(xn@fw)
        fwd=nrm(pr+.06*nrm(q0)*(1 if np.linalg.norm(q0)>.05 else 0)+1e-9)
        R[U]=frm(x,fwd); 
        R[K]=np.stack([R[U][:,0],nrm(np.cross(-nrm(yv),R[U][:,0])),-nrm(yv)],1); R[K][:,0]=nrm(np.cross(R[K][:,1],R[K][:,2]))
        P[K]=k;P[F]=ank
        # ayak donusu: iki matrisin kutupsal karisimi
        M=fI*w+fF*(1-w)
        if abs(w-.5)<.499: u_,_,v_=np.linalg.svd(M); M=u_@np.diag([1,1,np.linalg.det(u_@v_)])@v_
        R[F]=M; pos(T)
        lt=S.toe-S.ball; tb=np.clip(pt-np.degrees(np.arcsin(np.clip((p[2]+.004)/lt,0,1))),0,66)*w; R[T]=R[F]@rx(tb*D)
        # kol
        Sh,Ua,La,Ha,Fi,Th=[a+x for x in('Shoulder','UpperArm','LowerArm','Hand','Fingers','Thumb')]
        pos(Sh); fl,ab,tw,eb=g(q+'a'); shr=np.clip(ab-60,0,90)*.25+g('sh')[0 if a=='Right' else 1]; R[Sh]=R['Chest']@ry(-sg*shr*D)@rz(sg*np.clip(fl-50,0,80)*.12*D); pos(Ua)
        ab2=ab
        for _ in range(8):
            uR=R['Chest']@ry(-sg*ab2*D)@rx(fl*D)@rz(sg*tw*D); e=P[Ua]+uR@np.array([0,0,-S.A1]); lR=uR@rx(eb*D); hh=e+lR@np.array([0,0,-S.A2])
            bad=False
            for p_ in(e,hh,hh+lR@np.array([0,0,-.08])):
                l=R['Chest'].T@(p_-P['Chest']); 
                if -.36<l[2]<.12 and (l[0]/.235)**2+(l[1]/.175)**2<1: bad=True
            if not bad or ab2>75: break
            ab2+=5
        wh=np.clip(g(q+'hw')[0],0,1)
        if wh>0:
            tgt=g(q+'h')*wh+hh*(1-wh); pol=nrm(e-(P[Ua]+hh)/2+1e-6)*(1-wh)+wh*nrm(R['Chest']@np.array([sg*.8,-.35,-.6]))
            pol=pol+np.array([0,0,2.2])*wh*(1-ss01((tgt[2]-.12)/.5))*ss01((1.0-P[Ua][2])/.7); e,hh=ik(P[Ua],tgt,S.A1,S.A2,nrm(pol)); 
            fh=nrm(hh-e); uR2=frm(e-P[Ua],fh-nrm(e-P[Ua])*.2+1e-4); lR2=frm(hh-e,nrm(P[Ua]-e)+1e-4); uR,lR=uR2,lR2
        R[Ua]=uR;R[La]=lR;P[La]=e;P[Ha]=hh; R[Ha]=lR
        v=lR@np.array([0,0,-1.]); tz=hh[2]+v[2]*.15
        if tz<.035:
            nz=np.clip((.035-hh[2])/.15,-.97,.6); hz=np.array([v[0],v[1],0])+.25*np.array([*(R['Chest']@np.array([0,0,1.]))[:2],0])+1e-6*np.array([0,1,0]); hz=nrm(hz)*np.sqrt(1-nz*nz); hv=hz+np.array([0,0,nz]); R[Ha]=align(v,hv)@lR
        fs=g('fist')[0]; pos(Fi); R[Fi]=R[Ha]@ry(sg*fs*75*D); pos(Th); R[Th]=R[Ha]@ry(sg*fs*25*D)
    return R,P
def clearance(S,R,P):
    m=min(P[b][2]-r for b,r in RAD.items()); hc=P['Head']+R['Head']@np.array([0,0,.16]); m=min(m,hc[2]-.185)
    for a in('Right','Left'):
        ft=P[a+'Hand']+R[a+'Hand']@np.array([0,0,-.15]); m=min(m,ft[2]-.03)
    return m
def sole(S,R,P,a):
    F=a+'Foot';T=a+'Toes'
    return min((P[F]+R[F]@np.array([0,-S.heel*.9,-S.ank]))[2],(P[F]+R[F]@np.array([0,S.ball,-S.ank]))[2],(P[T]+R[T]@np.array([0,S.toe-S.ball-.02,-.035]))[2])
def partpt(S,R,P,part):
    """temas yuzeyi noktasi + disa normal"""
    a={'r':'Right','l':'Left'}.get(part[0]); sg=1 if a=='Right' else -1
    def L(b,o,n): return P[b]+R[b]@np.array(o,float),nrm(R[b]@np.array(n,float))
    k=part[1:]
    if part=='head': return L('Head',(0,.15,.17),(0,1,.35))
    if part=='top': return L('Head',(0,.03,.33),(0,.1,1))
    if part=='chest': return L('Chest',(0,.13,.08),(0,1,.25))
    if part=='neck': return L('Neck',(0,-.10,.06),(0,-.75,.65))
    if part=='hands': 
        p=(P['RightHand']+P['LeftHand'])/2; f=(R['RightHand']@np.array([0,0,-1.])+R['LeftHand']@np.array([0,0,-1.])); return p+nrm(f)*.02,nrm(f)
    if part=='hug':
        return L('Chest',(0,.13,-.02),(0,1,0))
    h=S.ank
    if k=='fin': return L(a+'Foot',(-sg*.06,.05,-h*.35),(-sg,.0,0))
    if k=='fout': return L(a+'Foot',(sg*.07,.08,-h*.35),(sg*.8,.6,0))
    if k=='flace': return L(a+'Foot',(0,S.toe*.72,-h*.25),(0,.8,.6))
    if k=='ftoe': return L(a+'Foot',(0,S.toe,-h*.6),(0,1,0.1))
    if k=='fheel': return L(a+'Foot',(0,-S.heel,-h*.45),(0,-1,0))
    if k=='fsole': return L(a+'Foot',(0,S.ball,-h),(0,0,-1))
    if k=='ftop': return L(a+'Foot',(0,S.ball*.9,-h*.25),(0,.25,1))
    if k=='k': return L(a+'LowerLeg',(0,.07,.05),(0,.75,.6))
    if k=='th': return L(a+'UpperLeg',(0,.095,-S.L1*.8),(0,1,0))
    if k=='s': return L(a+'UpperArm',(0,0,.07),(0,.1,1))
    if k=='h': return L(a+'Hand',(0,0,-.10),(0,.3,-1))
    raise KeyError(part)
def lowpass(x,dur,ts):  return x
def build(S,spec):
    dur=spec['dur'];loop=spec.get('loop',False);fps=spec.get('fps',60 if dur<=2 else 30)
    n=max(2,int(round(dur*fps)))+1; ts=np.linspace(0,dur,n)
    C=spec['gen'](S,ts) if 'gen' in spec else None
    C2=sample(spec.get('keys',[(0,{})]),ts,loop,dur)
    if C: 
        for k in C2:
            if k in C and not any(k in p for _,p in spec.get('keys',[])): C2[k]=C[k]
            elif k in C and k in spec.get('add',()): C2[k]=C2[k]+C[k]
    C=C2
    # yerde surunerek yer degistiren ayaga otomatik adim kaldirmasi
    if 'gen' not in spec:
        for q in('r','l'):
            kk=[(t,p) for t,p in spec['keys'] if q+'f' in p]
            for (t0,a),(t1,b) in zip(kk,kk[1:]):
                if spec.get('slide') and t0<spec.get('slide_end',dur*.6): continue
                if a.get(q+'w',1)<1 or b.get(q+'w',1)<1: continue
                d=np.hypot(a[q+'f'][0]-b[q+'f'][0],a[q+'f'][1]-b[q+'f'][1])
                if d>.012 and a[q+'f'][2]<.012 and b[q+'f'][2]<.012 and t1>t0:
                    u=np.clip((ts-t0)/(t1-t0),0,1); C[q+'f'][:,2]+=np.sin(np.pi*u)**1.0*min(.09,.02+.25*d)
    if 'gen' not in spec:
        for q in('r','l'):
            f=C[q+'f']; pl=(C[q+'w'][:,0]>.985)&(f[:,2]<.008)
            if spec.get('slide'): pl&=ts>spec.get('slide_end',dur*.6)
            yw_=C['yw'][:,0]+C[q+'fr'][:,2]; off=np.stack([np.sin(yw_*D),np.cos(yw_*D)],1)*S.ball; bp=f[:,:2]+off
            i=0; cor=np.zeros((n,2)); wt=np.zeros(n); fd=max(2,int(.11*fps))
            while i<n:
                if not pl[i]: i+=1; continue
                j=i
                while j+1<n and pl[j+1]: j+=1
                m=(i+j)//2 if i>0 and j<n-1 else (i if i==0 else j)
                if i==0 and j==n-1: m=0
                dv=bp[m]-bp[i:j+1]
                if np.abs(dv).max()<(.45 if spec.get("pivot") else .20):
                    cor[i:j+1]=dv; wt[i:j+1]=1
                    for k in range(1,fd+1):
                        w_=1-ss01(k/(fd+1))
                        for z,src in((i-k,i),(j+k,j)):
                            if 0<=z<n and not pl[z] and w_>wt[z]: cor[z]=cor[src]*w_; wt[z]=w_
                i=j+1
            C[q+'f'][:,:2]+=cor
    # ayak erisimi: kalcayi indir
    dr=np.zeros(n)
    for i in range(n):
        R,P=solve(S,C,i)
        for a,q in(('Right','r'),('Left','l')):
            if C[q+'w'][i][0]>.95 and C[q+'f'][i][2]<.02:
                hip=P[a+'UpperLeg']; pt=C[q+'fr'][i][0]; 
                # gercek bilek hedefi
                Yy=rz(-C['yw'][i][0]*D); fI=Yy@eul(pt,0,C[q+'fr'][i][2]); piv=np.array([0,S.ball,-S.ank]) if pt>0 else np.array([0,-S.heel*.8,-S.ank]); fl=Yy@eul(0,0,C[q+'fr'][i][2])
                t=C[q+'f'][i]+np.array([0,0,S.ank])+(fl@piv-fI@piv)*min(1,abs(pt)/12)
                h=np.hypot(*(hip-t)[:2]); M=(S.L1+S.L2)*.992
                if h<M: dr[i]=max(dr[i],(hip[2]-t[2])-np.sqrt(M*M-h*h))
                else: dr[i]=max(dr[i],.45)
    md='wrap' if loop else 'nearest'
    if dr.max()>0:
        k=max(3,int(.10*fps)); dr=np.maximum(gaussian_filter1d(maximum_filter1d(np.maximum(dr,0),2*k+1,mode=md),k*.6,mode=md),0)
    lf=np.zeros(n); raw=np.zeros(n)
    for i in range(n):
        R,P=solve(S,C,i,dr[i]); c=clearance(S,R,P); G=np.clip(C['g'][i][0],0,1); raw[i]=max(0,-c); lf[i]=(-c)*G
    k=max(1,int(.03*fps)); rs=gaussian_filter1d(maximum_filter1d(raw,2*k+1,mode=md),k*.7,mode=md); lf=np.maximum(lf,np.where(C['g'][:,0]>.02,np.maximum(lf,raw),rs)); lf=np.maximum(gaussian_filter1d(lf,.8,mode=md),0)+np.minimum(lf,0)*(C['g'][:,0]>0)
    Rs=[];Ps=[]
    for i in range(n):
        R,P=solve(S,C,i,dr[i],lf[i])
        # taban zemin alti ise bilegi kaldir (sadece FK bacaklarda olur)
        for a,q in(('Right','r'),('Left','l')):
            s_=sole(S,R,P,a)
            if s_<-.002:
                C[q+'f'][i][2]+=-s_; 
                if C[q+'w'][i][0]<.999:
                    up=np.array([0,0,-s_]); hipp=P[a+'UpperLeg']; fw=nrm(P[a+'LowerLeg']-(hipp+P[a+'Foot'])/2+R['Hips']@np.array([0,.02,0]))
                    kk,an=ik(hipp,P[a+'Foot']+up,S.L1,S.L2,fw); fr=P[a+'Foot'].copy()
                    for b,pp,cc in((a+'UpperLeg',hipp,kk),(a+'LowerLeg',kk,an)):
                        v=nrm(cc-pp); r0=R[b][:,0]; r0=nrm(r0-v*(r0@v)); R[b]=np.stack([r0,np.cross(-v,r0),-v],1)
                    P[a+'LowerLeg']=kk; P[a+'Toes']=P[a+'Toes']+an-fr; P[a+'Foot']=an
        Rs.append(R);Ps.append(P)
    # kok hareketi
    hx=np.array([p['Hips'][:2] for p in Ps]); yaw=C['yw'][:,0]; root=np.zeros((n,2)); ry_=np.zeros(n)
    if spec.get('travel'):
        m=max(1,.09*fps); root=np.stack([gaussian_filter1d(hx[:,j],m,mode='nearest') for j in(0,1)],1); e=ss01(ts/max(.15,dur*.2)); root=root*e[:,None]-hx[0]*0; root=root-root[0]
    if spec.get('turn'): ry_=yaw-yaw[0]
    if spec.get('vel'): root=np.outer(ts,np.array(spec['vel']))*0
    y0=yaw[0]
    if abs(y0)>1:   # klip her zaman kok yonune bakarak baslar
        Z=rz(y0*D); Rs=[{k:Z@v for k,v in r.items()} for r in Rs]; Ps=[{k:Z@v for k,v in p.items()} for p in Ps]; root=root@Z[:2,:2].T
        spec=dict(spec); spec['c']=[(c_[0],c_[1],{k:(tuple(Z@np.array(v,float)) if k in('out','in','d','p') else v) for k,v in (c_[2] if len(c_)>2 else {}).items()}) for c_ in spec.get('c',[])]
    # top
    ball,cont=balltrack(S,spec,ts,Rs,Ps)
    return dict(name=spec['name'],ts=ts,fps=fps,R=Rs,P=Ps,C=C,root=root,yaw=ry_,ball=ball,contacts=cont,loop=loop,spec=spec,dur=dur)
def ss01(x): x=np.clip(x,0,1); return x*x*(3-2*x)
RB=.11;G=9.81
def balltrack(S,spec,ts,Rs,Ps):
    cs=spec.get('c')
    if not cs: return None,[]
    n=len(ts); pts=[]
    for c in cs:
        t,part=c[0],c[1]; o=c[2] if len(c)>2 else {}
        i=int(np.argmin(abs(ts-t)))
        if part=='at': p=np.array(o['p'],float); gap=0
        else:
            s_,nn=partpt(S,Rs[i],Ps[i],part)
            if 'd' in o: nn=nrm(np.array(o['d'],float))
            p=s_+nn*RB; gap=0
            if p[2]<RB or o.get('gr'):
                q=p.copy(); q[2]=RB; gap=abs(np.linalg.norm(q-s_)-RB); 
                h=q[:2]-s_[:2]; dz=RB-s_[2]; need=np.sqrt(max(0,RB**2-dz**2)) ; L=np.linalg.norm(h)
                if L>1e-4: q[:2]=s_[:2]+h/L*max(need,.02)
                gap=max(0,np.linalg.norm(q-s_)-RB); p=q
        pts.append(dict(t=ts[i],i=i,p=p,part=part,o=o,gap=gap))
    B=np.zeros((n,3))
    def seg(p,v,t0,i0,i1,grav):
        q=p.copy();vv=v.copy();dt=ts[1]-ts[0]
        for i in range(i0,i1):
            B[i]=q; 
            if grav: vv[2]-=G*dt
            q=q+vv*dt
            if q[2]<RB: q[2]=RB; vv[2]=-vv[2]*.6 if abs(vv[2])>.6 else 0; vv[:2]*=.985
    a=pts[0]; inn=np.array(a['o'].get('in',(0,0,0)),float)
    for i in range(0,a['i']+1): 
        t=ts[i]-a['t']; B[i]=a['p']+inn*t; 
        if abs(inn[2])>1e-6: B[i][2]-=.5*G*t*t
        B[i][2]=max(B[i][2],RB)
    for a,b in zip(pts,pts[1:]):
        T=b['t']-a['t']; 
        if a['o'].get('hold'):
            for i in range(a['i'],b['i']+1):
                s_,nn=partpt(S,Rs[i],Ps[i],a['part']); 
                if 'd' in a['o']: nn=nrm(np.array(a['o']['d'],float))
                B[i]=s_+nn*RB; B[i][2]=max(B[i][2],RB)
            b['p']=B[b['i']].copy(); continue
        air=max(a['p'][2],b['p'][2])>RB+.03 or a['o'].get('air')
        for i in range(a['i'],b['i']+1):
            t=ts[i]-a['t']; v=(b['p']-a['p'])/T; B[i]=a['p']+v*t
            if air: B[i][2]+=.5*G*t*(T-t)
            B[i][2]=max(B[i][2],RB)
    z=pts[-1]
    if z['o'].get('hold'):
        for i in range(z['i'],n):
            s_,nn=partpt(S,Rs[i],Ps[i],z['part']); nn=nrm(np.array(z['o']['d'],float)) if 'd' in z['o'] else nn
            B[i]=s_+nn*RB; B[i][2]=max(B[i][2],RB)
    else:
        out=np.array(z['o'].get('out',(0,0,0)),float); seg(z['p'],out,z['t'],z['i'],n,True)
    return B,pts
