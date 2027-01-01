"""Animasyon kutuphanesi. Koordinat: (sag, ileri, yukari) m; aci: derece. Her klip anahtar poz + top temasi tanimidir."""
import numpy as np
from skel import rz,D,ss01
CL={}
def add(cat,name,tr,dur,keys=None,**k):
    d=dict(cat=cat,name=name,tr=tr,dur=dur,**k)
    if keys is not None: d['keys']=keys
    CL[name]=d
SWAP={'rf':'lf','rfr':'lfr','rw':'lw','rl':'ll','ra':'la','rhw':'lhw','rh':'lh','rkn':'lkn'}; SWAP.update({v:k for k,v in list(SWAP.items())})
NOS={'head','top','chest','neck','hands','hug','at'}
def mir(name,new,tr):
    a=CL[name]
    def mp(p):
        o={}
        for c,v in p.items():
            v=tuple(v) if not np.isscalar(v) else v
            k=SWAP.get(c,c)
            if c in('hp','rf','lf','rh','lh'): v=(-v[0],)+v[1:]
            elif c in('hr','sp','hd'): v=(v[0],-v[1],-v[2])
            elif c in('rfr','lfr'): v=(v[0],v[1],-v[2])
            elif c=='yw': v=-v if np.isscalar(v) else (-v[0],)
            elif c=='sh': v=(v[1],v[0])
            o[k]=v
        return o
    d=dict(a); d.update(name=new,tr=tr,keys=[(t,mp(p)) for t,p in a['keys']])
    if 'c' in a:
        cc=[]
        for c in a['c']:
            o=dict(c[2]) if len(c)>2 else {}
            for q in('d','out','in','p'):
                if q in o: o[q]=(-o[q][0],)+tuple(o[q][1:])
            pt=c[1]; pt=pt if pt in NOS else {'r':'l','l':'r'}[pt[0]]+pt[1:]; cc.append((c[0],pt,o))
        d['c']=cc
    CL[new]=d
def ST(r=0,f=0,y=0,w=.15,low=.05,lean=6,stag=.0,**o):
    """ayakta dengeli durus; (r,f) konum, y yon"""
    M=rz(-y*D); a=M@np.array([w,-stag,0]); b=M@np.array([-w,stag,0])
    d=dict(hp=(r,f,-low),hr=(lean*.5,0,0),yw=y,sp=(lean,0,0),hd=(-lean*.9,0,0),rf=(r+a[0],f+a[1],0),lf=(r+b[0],f+b[1],0),rfr=(0,0,8),lfr=(0,0,-8),rw=1,lw=1,
      ra=(8,18,20,28),la=(8,18,20,28),rhw=0,lhw=0,fist=.35,g=0,rl=(0,5,10,0),ll=(0,5,10,0),rkn=0,lkn=0,sh=(0,0))
    d.update(o); return d
def RD(r=0,f=0,y=0,**o):
    k=dict(w=.24,low=.14,lean=14,ra=(18,34,25,55),la=(18,34,25,55)); k.update(o); return ST(r,f,y,**k)
# ---------------------------------------------------------------- KOSU URETICISI
def gait(v,T,duty,lift,lean,arm,bob,low,dr=0,toe=45,strike=0,w=.085,elb=75,yawh=8,abd=16,roll=3,arm0=0,tired=0,heel=0):
    def G(S,ts):
        n=len(ts);C={k:[] for k in('hp','hr','sp','hd','rf','lf','rfr','lfr','ra','la','rw','lw')}
        st=v*duty*T; d=np.array([np.sin(dr*D),np.cos(dr*D)])
        for t in ts:
            ph=t/T
            for q,sg,o in(('r',1,0),('l',-1,.5)):
                p=(ph+o)%1
                if p<duty:
                    a=p/duty; x=st/2-st*a; z=0; pt=toe*ss01((a-.55)/.45)-strike*(1-ss01(a/.22))
                else:
                    u=(p-duty)/(1-duty); m=-v*(1-duty)*T*.45; h0,h1,h2,h3=2*u**3-3*u*u+1,u**3-2*u*u+u,-2*u**3+3*u*u,u**3-u*u
                    x=h0*(-st/2)+h1*m+h2*(st/2)+h3*m; z=lift*np.sin(np.pi*u**.72)**1.3
                    pt=(toe+heel*np.sin(np.pi*min(1,u/.55)))*(1-ss01(u/.75))-max(strike,8)*ss01((u-.6)/.25)*(1-(0 if strike else ss01((u-.88)/.12)))
                lat=w*(1+.0) 
                C[q+'f'].append((sg*lat+x*d[0],x*d[1],z)); C[q+'fr'].append((pt,0,sg*6)); C[q+'w'].append((1,))
            c=np.cos(2*np.pi*(ph-duty/2)); c2=np.cos(4*np.pi*(ph-duty/2)); cy=np.cos(2*np.pi*ph); br=np.sin(2*np.pi*ph)
            C['hp'].append((.025*c,lean*.0008,-low-bob*c2)); C['hr'].append((lean*.55*np.cos(dr*D),roll*c+lean*.25*np.sin(dr*D),-yawh*cy*np.cos(dr*D)))
            C['sp'].append((lean*.6+tired*14+2*c2,-roll*1.2*c,yawh*2.1*cy)); C['hd'].append((-lean*.95-tired*4,roll*.3*c,-yawh*1.1*cy))
            C['ra'].append((arm0-arm*cy,abd+arm*.06,22,elb+arm*.35*(-cy))); C['la'].append((arm0+arm*cy,abd+arm*.06,22,elb+arm*.35*cy))
        return {k:np.array(x,float) for k,x in C.items()}
    return G
def loco(name,tr,v,T,duty,**k):
    dr=k.get('dr',0); add('Locomotion',name,tr,T,gen=gait(v,T,duty,**k),loop=True,fps=60,vel=(v*np.sin(dr*D),v*np.cos(dr*D)),keys=[(0,{'fist':k.get('elb',75)/110})])
loco('WalkSlow','Yavaş yürüme',.9,1.2,.62,lift=.07,lean=2,arm=14,bob=.012,low=.045,strike=14,toe=38,elb=14,yawh=5)
loco('Walk','Normal yürüme',1.45,1.0,.60,lift=.09,lean=4,arm=24,bob=.018,low=.06,strike=18,toe=45,elb=20,yawh=7)
loco('Jog','Hafif koşu',3.0,.74,.38,lift=.20,lean=9,arm=34,bob=.030,low=.085,toe=50,elb=78)
loco('Run','Normal koşu',5.0,.62,.30,lift=.30,lean=14,arm=46,bob=.034,low=.095,toe=55,elb=85,yawh=10)
loco('Sprint','Sprint',7.0,.52,.245,lift=.37,lean=21,arm=60,bob=.032,low=.10,toe=60,elb=90,yawh=12)
loco('SprintMax','Maksimum hızda koşu',8.4,.46,.23,lift=.42,lean=25,arm=70,bob=.030,low=.10,toe=62,elb=92,yawh=13)
loco('Run_Heavy','Ağır koşu (güçlü oyuncu)',5.0,.70,.31,lift=.24,lean=12,arm=40,bob=.045,low=.115,toe=48,elb=75,yawh=12,abd=26,roll=6,w=.12)
loco('Sprint_Heavy','Ağır sprint',6.6,.58,.255,lift=.32,lean=19,arm=54,bob=.044,low=.12,toe=54,elb=82,yawh=14,abd=26,roll=6,w=.12)
loco('Run_Agile','Çevik koşu (kısa hızlı adım)',5.0,.50,.30,lift=.28,lean=15,arm=42,bob=.022,low=.11,toe=56,elb=98,yawh=8,abd=14)
loco('Sprint_Agile','Çevik sprint',7.4,.43,.245,lift=.36,lean=23,arm=56,bob=.022,low=.11,toe=62,elb=102,yawh=10,abd=14)
loco('Run_Tired','Yorgun koşu',4.0,.74,.36,lift=.17,lean=12,arm=24,bob=.042,low=.11,toe=42,elb=58,yawh=11,roll=6,tired=1,abd=22)
loco('WalkBack','Geri geri yürüme',1.1,1.0,.60,lift=.08,lean=6,arm=14,bob=.014,low=.07,dr=180,toe=10,elb=40)
loco('RunBack','Geri geri koşma',3.0,.60,.40,lift=.16,lean=12,arm=26,bob=.022,low=.12,dr=180,toe=14,elb=80)
def strafe(name,tr,v,T,sg):
    def G(S,ts):
        C={k:[] for k in('hp','hr','sp','hd','rf','lf','rfr','lfr','ra','la','rw','lw')}; duty=.5; st=v*duty*T
        for t in ts:
            for q,s_,o in(('r',1,0 if sg>0 else .42),('l',-1,.42 if sg>0 else 0)):
                p=(t/T+o)%1
                if p<duty: x=st/2-st*p/duty; z=0
                else:
                    u=(p-duty)/(1-duty); x=-st/2+st*ss01(u); z=.07*np.sin(np.pi*u)
                C[q+'f'].append((s_*.27+x*sg,0,z)); C[q+'fr'].append((6 if z>0 else 0,0,s_*12)); C[q+'w'].append((1,))
            c=np.sin(2*np.pi*t/T); C['hp'].append((.02*c,0,-.15+.018*np.cos(4*np.pi*t/T))); C['hr'].append((9,sg*4,0)); C['sp'].append((12,-sg*2,0)); C['hd'].append((-16,0,0))
            C['ra'].append((20+6*c,42,25,60)); C['la'].append((20-6*c,42,25,60))
        return {k:np.array(x,float) for k,x in C.items()}
    add('Locomotion',name,tr,T,gen=G,loop=True,fps=60,vel=(v*sg,0),keys=[(0,{})])
strafe('StrafeRight','Sağa yan adım',2.2,.56,1); strafe('StrafeLeft','Sola yan adım',2.2,.56,-1)
# ---------------------------------------------------------------- BEKLEME / CANLILIK
def breathe(d,n=2,amp=1.,**o):
    k=[]
    for i in range(2*n+1):
        b=(i%2)*amp; k.append((d*i/(2*n),ST(low=.045+.008*(1-b),lean=6-2.5*b,sh=(3*b,3*b),ra=(8,18+2*b,20,28),la=(8,18+2*b,20,28),**o)))
    return k
add('Locomotion','Idle','Bekleme',4,[(0,ST(stag=.03)),(1,ST(.05,0,stag=.03,sp=(3,-4,0),hr=(3,3,0),sh=(3,3))|{'rf':(.15,-.03,0),'lf':(-.15,.03,0)}),(2,ST(stag=.03)),(3,ST(-.05,0,sp=(3,4,0),hr=(3,-3,0),sh=(3,3))|{'rf':(.15,-.03,0),'lf':(-.15,.03,0)}),(4,ST(stag=.03))],loop=True)
add('Locomotion','Breathe','Nefes alma',4,breathe(4),loop=True)
LOOKR=ST(hd=(-4,0,62),sp=(5,0,14)); LOOKL=ST(hd=(-4,0,-62),sp=(5,0,-14))
add('Locomotion','LookRight','Sağa bakma',1.8,[(0,ST()),(.5,LOOKR),(1.2,LOOKR),(1.8,ST())]); add('Locomotion','LookLeft','Sola bakma',1.8,[(0,ST()),(.5,LOOKL),(1.2,LOOKL),(1.8,ST())])
add('Reactions','ShiftWeight','Ağırlık aktarma',3,[(0,ST()),(.7,ST()|{'hp':(.10,0,-.06),'hr':(3,8,0),'sp':(5,-10,0),'lfr':(18,0,-10)}),(1.5,ST()),(2.2,ST()|{'hp':(-.10,0,-.06),'hr':(3,-8,0),'sp':(5,10,0),'rfr':(18,0,10)}),(3,ST())],loop=True)
add('Reactions','TrackBall','Topu takip etme',3,[(0,RD(low=.09,hd=(-10,0,-35))),(1,RD(low=.10,hd=(-10,0,10),sp=(12,0,5))),(2,RD(low=.09,hd=(-10,0,38),sp=(12,0,10))),(3,RD(low=.09,hd=(-10,0,-35)))],loop=True)
add('Reactions','CallForPass','Pas isteme',1.8,[(0,ST()),(.35,RD(low=.08,ra=(150,35,0,15),sp=(4,-6,-8),fist=.1)),(.6,RD(low=.08,ra=(165,20,0,45),sp=(4,-6,-8),fist=.1)),(.85,RD(low=.08,ra=(150,35,0,10),sp=(4,-6,-8),fist=.1)),(1.1,RD(low=.08,ra=(165,20,0,45),sp=(4,-6,-8),fist=.1)),(1.8,ST())])
add('Reactions','PointSpace','Boş alan gösterme',1.7,[(0,ST()),(.4,ST(ra=(80,45,0,5),sp=(5,0,22),hd=(-5,0,35),fist=.6)),(1.1,ST(ra=(84,48,0,8),sp=(5,0,24),hd=(-5,0,38),fist=.6)),(1.7,ST())])
add('Reactions','Shout','Takım arkadaşına seslenme',1.7,[(0,ST()),(.4,RD(low=.08,rhw=1,lhw=1,rh=(.13,.25,1.44),lh=(-.13,.25,1.44),sp=(10,0,0),hd=(-22,0,0),fist=.2)),(.8,RD(low=.10,rhw=1,lhw=1,rh=(.14,.30,1.38),lh=(-.14,.30,1.38),sp=(18,0,0),hd=(-26,0,0),fist=.2)),(1.2,RD(low=.08,rhw=1,lhw=1,rh=(.13,.25,1.44),lh=(-.13,.25,1.44),sp=(10,0,0),hd=(-22,0,0),fist=.2)),(1.7,ST())])
add('Reactions','PointMark','Rakibi işaret etme',1.5,[(0,ST()),(.35,ST(la=(85,12,0,4),sp=(7,0,8),fist=.6)),(.6,ST(la=(70,12,0,14),sp=(7,0,8),fist=.6)),(.85,ST(la=(88,12,0,4),sp=(7,0,8),fist=.6)),(1.5,ST())])
def tired(b): return ST(low=.13+.01*b,w=.2,hr=(22-2*b,0,0),sp=(44-5*b,0,0),hd=(-22-6*b,0,0),rhw=1,lhw=1,rh=(.17,.20,.66),lh=(-.17,.20,.66),fist=.3)
add('Reactions','TiredKnees','Yorulunca eller dizde',3,[(i*.5,tired(i%2)) for i in range(7)],loop=True)
add('Reactions','TiredBreathe','Yorgun nefes',2.4,[(i*.4,ST(low=.07+.012*(i%2),lean=16-5*(i%2),sh=(7*(i%2),7*(i%2)),hd=(-4,0,0),ra=(6,20,15,14),la=(6,20,15,14))) for i in range(7)],loop=True)
add('Reactions','FixJersey','Formayı düzeltme',2,[(0,ST()),(.5,ST(rhw=1,lhw=1,rh=(.16,.24,.98),lh=(-.16,.24,.98),hd=(18,0,0),fist=.8)),(.9,ST(rhw=1,lhw=1,rh=(.17,.27,1.10),lh=(-.17,.27,1.10),hd=(14,0,0),fist=.8)),(1.3,ST(rhw=1,lhw=1,rh=(.16,.24,.94),lh=(-.16,.24,.94),hd=(8,0,0),fist=.8)),(2,ST())])
# ---------------------------------------------------------------- HIZLANMA / DURMA / DONUS
add('Locomotion','Accelerate','Ani hızlanma',.8,[(0,RD()),(.15,RD(0,.12,low=.2,hr=(24,0,0),sp=(22,0,0),hd=(-34,0,0),ra=(-45,20,10,70),la=(65,16,20,90))|{'rf':(.14,-.02,0),'rfr':(30,0,6),'lf':(-.11,.30,.12)}),(.3,RD(0,.5,low=.15,hr=(26,0,0),sp=(18,0,0),hd=(-32,0,0),ra=(20,18,20,80),la=(20,18,20,80))|{'rf':(.14,.02,.0),'rfr':(62,0,6),'lf':(-.10,.58,0)}),(.45,RD(0,.95,low=.12,hr=(24,0,0),sp=(16,0,0),hd=(-30,0,0),ra=(65,16,20,90),la=(-50,20,10,75))|{'rf':(.10,1.1,.16),'rfr':(10,0,6),'lf':(-.10,.60,0),'lfr':(55,0,-6)}),(.6,RD(0,1.5,low=.11,hr=(20,0,0),sp=(14,0,0),hd=(-26,0,0),ra=(10,18,20,80),la=(20,18,20,80))|{'rf':(.10,1.6,0),'lf':(-.10,1.15,.25),'lfr':(70,0,-6)}),(.8,RD(0,2.3,low=.11,hr=(16,0,0),sp=(12,0,0),hd=(-22,0,0),ra=(-45,20,10,75),la=(60,16,20,90))|{'rf':(.10,1.72,.04),'rfr':(60,0,6),'lf':(-.10,2.5,.1)})],travel=True)
def brake(f,d1,slide): return [(0,RD(0,0,low=.11,hr=(10,0,0),ra=(40,20,20,80),la=(-30,20,20,70))|{'rf':(.1,.1,.1),'lf':(-.1,-.1,0),'lfr':(30,0,-6)}),(.15,RD(0,f*.35,low=.19,hr=(-16,0,0),sp=(6,0,0),hd=(4,0,0),ra=(40,55,0,40),la=(30,55,0,40))|{'rf':(.14,f*.35+.42,0),'rfr':(-14,0,10),'lf':(-.14,f*.35+.05,.10)}),(.15+d1*.4,RD(0,f*.75,low=.24,hr=(-18,0,0),sp=(14,0,0),hd=(0,0,0),ra=(50,62,0,35),la=(40,62,0,35))|{'rf':(.16,f*.35+.42+slide,0),'rfr':(-6,0,10),'lf':(-.20,f*.75+.30,0),'lfr':(-4,0,-10)}),(.15+d1,RD(0,f,low=.16)|{'rf':(.2,f*.35+.42+slide,0),'lf':(-.2,f*.75+.30,0)})]
add('Locomotion','Decelerate','Ani yavaşlama',.75,brake(1.0,.6,.0),travel=True); add('Locomotion','StopSudden','Ani durma',.6,brake(.6,.45,0),travel=True); add('Locomotion','SlideStop','Kayarak durma',1.0,brake(1.35,.85,.50),travel=True,slide=True)
def turn(A,d,name):
    M=rz(-A*D); off=M@np.array([0,.45]+[0]); r2=off+M@np.array([.16,0,0]); l2=off+M@np.array([-.16,0,0]); s=min(1,A/90)
    add('Locomotion',name+'Right',f'{A} derece dönüş (sağ)',d,[(0,RD(low=.11,lean=12)|{'lf':(-.15,-.05,.06)}),(d*.22,RD(-.02,.06,y=A*.08,low=.15+.06*s,hr=(4-14*s,10*s+4,0),sp=(12,4+6*s,10*s),ra=(5,45,10,50),la=(35,45,10,55))|{'lf':(-.24,.16+.12*s,0),'lfr':(0,0,-4),'rf':(.15,0,0)}),
     (d*.5,RD(off[0]*.25,.05+off[1]*.2,y=A*.55,low=.17+.05*s,hr=(4,12*s+4,0),sp=(12,6,8),ra=(-10,42,10,60),la=(45,40,10,60))|{'lf':(-.24,.16+.12*s,0),'lfr':(28,0,-4-A*.15),'rf':(r2[0]*.5+.07,r2[1]*.5,.10)}),
     (d*.72,RD(off[0]*.7,off[1]*.7,y=A*.92,low=.13,hr=(8,5*s,0),ra=(30,25,20,65),la=(-10,30,20,65))|{'lf':(-.24,.16+.12*s,0),'lfr':(52,0,-4-A*.3),'rf':(r2[0],r2[1],0)}),
     (d*.88,RD(off[0]*.95,off[1]*.95,y=A,low=.11)|{'rf':(r2[0],r2[1],0),'lf':((l2[0]-.24)*.55,(l2[1]+.2)*.55,.08)}),(d,RD(off[0],off[1],y=A,low=.11,lean=12)|{'rf':tuple(r2),'lf':tuple(l2)})],travel=True,turn=True)
    mir(name+'Right',name+'Left',f'{A} derece dönüş (sol)')
for A,d in((45,.45),(90,.55),(135,.65),(180,.75)): turn(A,d,f'Turn{A}')
add('Locomotion','LoseBalance','Dengesini kaybetme',1.0,[(0,RD()),(.2,RD(.08,.12,low=.1,hr=(16,14,0),sp=(14,18,-10),ra=(60,95,0,15),la=(-30,80,0,20))|{'lf':(-.24,0,.1)}),(.45,RD(.18,.34,low=.12,hr=(22,-10,0),sp=(10,-22,12),ra=(-20,85,0,20),la=(80,100,0,10))|{'rf':(.24,0,0),'rfr':(30,0,8),'lf':(-.05,.5,0)}),(.75,RD(.1,.6,low=.16,hr=(26,8,0),sp=(20,14,-6),ra=(60,90,0,20),la=(10,90,0,20))|{'rf':(.3,.72,.0),'lf':(-.05,.5,0),'lfr':(20,0,-8)}),(1,RD(.1,.7,low=.15,hr=(20,4,0),sp=(20,6,0),ra=(30,75,0,30),la=(20,75,0,30))|{'rf':(.3,.72,0),'lf':(-.15,.66,0)})],travel=True)
add('Locomotion','RegainBalance','Dengesini yeniden kazanma',.9,[(0,RD(0,0,low=.15,hr=(20,4,0),sp=(20,6,0),ra=(30,75,0,30),la=(20,75,0,30))|{'rf':(.24,.02,0),'lf':(-.25,-.04,0)}),(.3,RD(0,.02,low=.2,hr=(4,-5,0),sp=(10,-6,0),ra=(20,88,0,20),la=(30,88,0,20))|{'rf':(.24,.02,0),'lf':(-.25,-.04,0)}),(.6,RD(0,0,low=.13,hr=(8,2,0),ra=(15,50,10,40),la=(15,50,10,40))|{'rf':(.24,.02,0),'lf':(-.25,-.04,0)}),(.9,RD())])
# ---------------------------------------------------------------- VURUS URETICISI (sut/pas)
def kick(cat,name,tr,part='rflace',c=(.07,.66,.03),fr=(38,0,0),wind=42,wk=85,fol=62,fk=18,fab=0,lean=10,lb=0,open_=22,out=(0,20,3),pw=1.,sup=(-.17,.50),arms=1.,hop=0,inn=None,extra=None,mirror=None,run=False,tc=.36,end=.85,d=None,**kw):
    s=tc/.36; f0=-.35 if run else 0
    k=[(0,(RD(0,f0,low=.11,hr=(12,0,0),ra=(-30,25,20,70),la=(45,25,20,80))|{'rf':(.1,f0+.15,0),'lf':(-.11,f0-.30,.18),'lfr':(50,0,-6)}) if run else RD(low=.09)),
     (.13*s,RD(-.02,.14,low=.10,hr=(8,-4,8*pw),sp=(8,0,10*pw),ra=(-15,40*arms,10,40),la=(25,55*arms,0,30))|{'lf':(sup[0],sup[1]*.55+f0*.2,.07),'lfr':(-8,0,-4),'rf':(.13,(0 if not run else .0),0),'rfr':(22,0,8)}),
     (.24*s,RD(-.06,.30,low=.12,hr=(-4-lb,-8,open_),sp=(4-lb,-5,16*pw),hd=(6,4,-open_*.9),ra=(-38*pw,58*arms,0,30),la=(35,82*arms,0,18),rw=0,rl=(-wind,10,wk,-20))|{'lf':(sup[0],sup[1],0),'lfr':(0,0,-2),'rf':(.12,-.1,.3)}),
     (tc,RD(-.07,.44-lb*.006,low=.12-hop*.5,hr=(-2-lb,-10,-4*pw),sp=(lean-lb,-4,-6*pw),hd=(10,4,4),ra=(-10,62*arms,0,25),la=(45,66*arms,0,25),rw=1)|{'lf':(sup[0],sup[1],0),'lfr':(0,0,-2),'rf':c,'rfr':fr}),
     (tc+.13*s,RD(-.05,.62,low=.07-hop,hr=(-6-lb,-6,-16*pw),sp=(lean*1.3,0,-20*pw),hd=(0,2,20*pw),ra=(-35,50*arms,0,30),la=(62*pw,42*arms,20,40),rw=0,rl=(fol,fab,fk,-25))|{'lf':(sup[0],sup[1],hop),'lfr':(24,0,-2),'rf':(.05,1.1,.5)}),
     (tc+.34*s,RD(0,.80,low=.13,hr=(10,2,-6),sp=(12,0,-6),ra=(10,40,10,45),la=(25,40,10,45),rw=1)|{'lf':(sup[0],sup[1],0),'lfr':(38,0,-6),'rf':(.12,.98,0),'rfr':(0,0,6)}),
     (tc+.50*s,RD(0,end,low=.12)|{'lf':(-.19,.75,.07),'lfr':(20,0,-6),'rf':(.13,.98,0)}),(tc+.68*s,RD(0,end+.08,low=.11)|{'lf':(-.22,.93,0),'rf':(.13,.98,0)})]
    if extra: k=extra(k)
    o={'out':out}; 
    if inn: o['in']=inn
    else: o['gr']=1
    add(cat,name,tr,round(tc+.68*s,2),k,travel=True,c=[(tc,part,o)],power=pw,**kw)
    if mirror: mir(name,*mirror)
K=lambda *a,**k: kick('Shooting',*a,**k)
K('ShotRight','Sağ ayak şut',mirror=('ShotLeft','Sol ayak şut'))
IN=dict(part='rfin',c=(.16,.56,.03),fr=(-4,0,68))
OUTF=dict(part='rfout',c=(.0,.56,.03),fr=(18,0,-34))
K('ShotPlaced','Ayak içi plase',**IN,wind=28,wk=55,fol=42,open_=14,pw=.7,out=(-2,15,2.5)); K('ShotOutside','Ayak dışı şut',**OUTF,out=(3,18,2.5),fab=14,pw=.85)
K('ShotPower','Sert şut',wind=58,wk=105,fol=84,fk=8,lean=16,open_=32,pw=1.25,hop=.05,out=(0,28,4),tc=.42); K('ShotGround','Yerden şut',c=(.07,.64,.02),lean=20,fol=38,out=(0,22,.2))
K('ShotCurve','Falsolu şut',part='rfin',c=(.14,.60,.03),fr=(16,0,42),wind=46,fol=58,fab=-22,open_=34,out=(5,18,4.5)); K('ShotChip','Aşırtma',part='rftoe',c=(.07,.50,.0),fr=(-4,0,0),wind=20,wk=60,fol=28,fk=40,lb=10,pw=.5,out=(0,6.5,7))
K('ShotLong','Uzaktan şut',wind=55,wk=100,fol=92,fk=6,lb=8,open_=30,pw=1.3,out=(0,26,8),tc=.45,run=True); K('ShotRunning','Koşarak şut',run=True,fol=74,pw=1.1,hop=.04,out=(0,25,3.5),tc=.38)
K('ShotFirstTime','Tek vuruş',wind=30,wk=70,fol=50,pw=.9,tc=.26,inn=(-2,-9,0),out=(0,21,3))
K('ShotHalfVolley','Yarım vole',c=(.10,.68,.10),fr=(40,0,0),lean=14,fol=58,inn=(0,-3,1.6),out=(0,24,3))
def vol(k): k[3][1].update(hr=(-8,-34,-14),sp=(4,-16,-8)); k[2][1].update(hr=(-4,-26,26),rl=(-20,58,95,-20)); k[4][1].update(hr=(-4,-28,-34),rl=(58,34,12,-25)); return k
K('ShotVolley','Tam vole',part='rflace',c=(.30,.68,.52),fr=(35,0,-22),inn=(1,-5,-3),out=(-1,25,1),pw=1.2,extra=vol,tc=.40)
A_=(95,70,0,20)
add('Shooting','ShotTurning','Dönerek şut',1.25,[(0,RD(y=-180)|{'rf':(-.2,0,0),'lf':(.2,0,0)}),(.18,RD(-.05,.1,y=-150,low=.15,hr=(6,8,0))|{'lf':(.05,.30,.06),'rf':(-.2,0,0),'rfr':(25,0,8)}),(.32,RD(-.08,.22,y=-70,low=.14,hr=(-4,-8,10),sp=(6,0,16),ra=(-35,60,0,30),la=(35,80,0,20))|{'lf':(-.17,.42,0),'lfr':(0,0,30),'rf':(.0,-.05,.0),'rfr':(40,0,8)}),(.44,RD(-.08,.30,y=-15,low=.13,hr=(-4,-10,18),sp=(4,0,16),ra=(-38,58,0,30),la=(35,80,0,18),rw=0,rl=(-45,12,90,-20))|{'lf':(-.17,.46,0),'lfr':(6,0,0)}),(.56,RD(-.07,.42,y=0,low=.12,hr=(-2,-10,-4),sp=(12,0,-6),ra=(-10,60,0,25),la=(45,66,0,25),rw=1)|{'lf':(-.17,.46,0),'rf':(.07,.64,.03),'rfr':(38,0,0)}),(.72,RD(-.05,.58,low=.08,hr=(-6,-6,-18),sp=(14,0,-20),la=(62,42,20,40),ra=(-35,50,0,30),rw=0,rl=(66,0,15,-25))|{'lf':(-.17,.46,0),'lfr':(25,0,0)}),(.95,RD(0,.76,rw=1)|{'rf':(.13,.9,0),'lf':(-.17,.46,0),'lfr':(38,0,-6)}),(1.25,RD(0,.85)|{'rf':(.13,.9,0),'lf':(-.22,.85,0)})],travel=True,turn=True,c=[(.56,'rflace',{'gr':1,'out':(0,22,3)})])
def overhead(d,t0,out,inn,nm,cat,tr,pw):
    a=t0
    return add(cat,nm,tr,d,[(0,RD()),(a*.45,RD(low=.24,hr=(-4,0,0),ra=(-30,35,0,30),la=(-30,35,0,30))),(a*.72,RD(0,-.10,low=-.10,hr=(-38,0,0),sp=(-12,0,0),hd=(10,0,0),ra=(50,70,0,20),la=(50,70,0,20),rw=0,lw=0,ll=(105,6,55,0),rl=(10,6,50,-20))|{'rf':(.14,0,.1),'lf':(-.14,0,.1)}),
     (a,RD(0,-.28,low=-.28,hr=(-98,0,0),sp=(-4,0,0),hd=(22,0,0),ra=(20,80,0,15),la=(20,80,0,15),rw=0,lw=0,rl=(104,2,8,-30),ll=(40,8,50,0))),
     (a+.13,RD(0,-.38,low=-.16,hr=(-128,0,0),sp=(10,0,0),hd=(30,0,0),ra=(-25,72,0,25),la=(-25,72,0,25),rw=0,lw=0,rl=(126,4,20,-20),ll=(72,8,45,0))),
     (a+.34,RD(0,-.50,low=.60,hr=(-104,0,0),sp=(22,0,0),hd=(34,0,0),ra=(-32,62,0,35),la=(-32,62,0,35),rw=0,lw=0,rl=(70,8,50,0),ll=(60,10,70,0),g=1)),
     (a+.6,RD(0,-.55,low=.66,hr=(-92,0,0),sp=(20,0,0),hd=(28,0,0),ra=(-20,58,0,40),la=(-20,58,0,40),rw=0,lw=0,rl=(48,10,80,0),ll=(48,10,80,0),g=1)),
     (a+.95,RD(0,-.45,low=.60,hr=(-38,0,0),sp=(38,0,0),hd=(-5,0,0),ra=(-45,42,0,15),la=(-20,40,0,15),rw=1,lw=1,g=1)|{'rf':(.20,-.02,0),'lf':(-.20,-.06,0)}),
     (a+1.3,RD(0,-.10,low=.36,hr=(28,0,0),sp=(32,0,0),hd=(-30,0,0),ra=(30,35,10,45),la=(30,35,10,45),g=0)|{'rf':(.20,-.02,0),'lf':(-.20,-.06,0)}),(d,RD(0,-.04)|{'rf':(.22,-.02,0),'lf':(-.22,-.06,0)})],c=[(a,'rfbk' if 0 else 'rflace',{'in':inn,'out':out,'d':(0,.45,1) if 0 else None} if 0 else {'in':inn,'out':out})],power=pw,travel=True)
overhead(1.95,.48,(0,-20,-1.5),(0,-1,-2),'ShotBicycle','Shooting','Röveşata',1.2)
def rab(k):
    k[2][1].update(rw=0,rl=(-38,14,80,-20)); k[3][1].update(hp=(.04,.40,-.13),hr=(4,8,-26)); k[4][1].update(rl=(16,-26,30,-20)); return k
K('ShotRabona','Rabona',part='rflace',c=(-.36,.42,.03),fr=(34,0,-26),sup=(-.13,.52),extra=rab,pw=.9,out=(1,16,4),fol=18,end=.7)
def heelk(k):
    k[2][1].update(rw=0,rl=(42,6,35,0),hr=(6,-6,0),sp=(10,0,0)); k[3][1].update(hp=(-.06,.34,-.12),hr=(14,-6,0),sp=(14,0,0)); k[4][1].update(rl=(-34,6,62,-10),hr=(18,-4,0),hp=(-.05,.44,-.10)); k[5][1].update(hp=(0,.5,-.12),rf=(.13,.62,0)); k[6][1].update(hp=(0,.5,-.12),rf=(.13,.62,0),lf=(-.20,.55,.05)); k[7][1].update(hp=(0,.55,-.11),rf=(.13,.62,0),lf=(-.22,.5,0)); return k
K('ShotHeel','Topuk vuruşu',part='rfheel',c=(.11,.50,.03),fr=(0,0,0),sup=(-.17,.42),extra=heelk,pw=.6,out=(0,-14,1.5))
add('Shooting','ShotScorpion','Akrep vuruşu',1.5,[(0,RD()),(.2,RD(low=.25,hr=(14,0,0),ra=(-20,40,0,40),la=(-20,40,0,40))),(.36,RD(0,.18,low=.0,hr=(58,0,0),sp=(6,0,0),hd=(-30,0,0),ra=(95,40,0,20),la=(95,40,0,20),rw=0,lw=0,rl=(-25,8,70,-20),ll=(-15,8,60,-20))),(.48,RD(0,.32,low=.18,hr=(92,0,0),sp=(-22,0,0),hd=(-34,0,0),ra=(118,30,0,25),la=(118,30,0,25),rw=0,lw=0,rl=(-32,8,104,-10),ll=(-30,8,100,-10))),(.66,RD(0,.46,low=.6,hr=(86,0,0),sp=(-16,0,0),hd=(-30,0,0),ra=(110,38,0,70),la=(110,38,0,70),rw=0,lw=0,rl=(-10,8,60,-20),ll=(-8,8,55,-20),g=1)),(.9,RD(0,.5,low=.5,hr=(62,0,0),sp=(-6,0,0),hd=(-30,0,0),ra=(70,30,0,30),la=(70,30,0,30),rw=0,lw=0,rl=(60,10,115,-30),ll=(5,8,60,-30),g=1)),(1.2,RD(0,.52,low=.34,hr=(34,0,0),sp=(20,0,0),hd=(-35,0,0),rw=1,lw=1)|{'rf':(.18,.66,0),'lf':(-.18,.25,0),'lfr':(50,0,-6)}),(1.5,RD(0,.6)|{'rf':(.18,.66,0),'lf':(-.22,.56,0)})],travel=True,c=[(.48,'rfheel',{'in':(0,-2,-3),'out':(0,18,2)})],power=.9)
add('Shooting','ShotDivingHeader','Uçarak kafa',1.6,[(0,RD()),(.2,RD(0,.15,low=.24,hr=(26,0,0),sp=(18,0,0),hd=(-30,0,0),ra=(-50,25,0,30),la=(-50,25,0,30))),(.36,RD(0,.60,low=.22,hr=(66,0,0),sp=(0,0,0),hd=(-42,0,0),ra=(-20,50,0,25),la=(-20,50,0,25),rw=0,lw=0,rl=(-15,6,20,-30),ll=(-5,6,35,-30))),(.5,RD(0,1.15,low=.28,hr=(84,0,0),sp=(6,0,0),hd=(-26,0,0),ra=(30,62,0,35),la=(30,62,0,35),rw=0,lw=0,rl=(-12,8,30,-30),ll=(-12,8,40,-30))),(.72,RD(0,1.75,low=.6,hr=(88,0,0),sp=(-16,0,0),hd=(-36,0,0),ra=(118,38,0,55),la=(118,38,0,55),rw=0,lw=0,rl=(-16,8,35,-30),ll=(-16,8,35,-30),g=1)),(1.0,RD(0,1.95,low=.6,hr=(80,0,0),sp=(-22,0,0),hd=(-34,0,0),ra=(95,35,0,40),la=(95,35,0,40),rw=0,lw=0,rl=(35,14,95,-30),ll=(-5,8,45,-30),g=1)),(1.3,RD(0,2.0,low=.36,hr=(36,0,0),sp=(20,0,0),hd=(-30,0,0),rw=1,lw=1)|{'rf':(.18,2.1,0),'lf':(-.18,1.7,0),'lfr':(50,0,-6)}),(1.6,RD(0,2.05)|{'rf':(.18,2.1,0),'lf':(-.22,2.02,0)})],travel=True,c=[(.5,'head',{'in':(0,-7,1),'out':(0,18,-1)})],power=1)
add('Shooting','ShotScissorAir','Havada makas',1.7,[(0,RD()),(.22,RD(low=.24,hr=(0,0,18),ra=(-20,40,0,40),la=(20,40,0,40))),(.36,RD(-.08,0,low=-.10,hr=(-20,-42,10),sp=(0,-6,0),ra=(20,75,0,20),la=(20,70,0,20),rw=0,lw=0,ll=(85,10,40,0),rl=(-15,45,85,-20))),(.48,RD(-.18,.02,low=-.14,hr=(-24,-66,-18),sp=(4,-4,-8),ra=(10,80,0,20),la=(30,70,0,30),rw=0,lw=0,rl=(62,22,10,-30),ll=(-10,8,60,0))),(.62,RD(-.26,.02,low=.12,hr=(-20,-74,-34),sp=(10,0,-10),ra=(10,70,0,30),la=(40,70,0,40),rw=0,lw=0,rl=(70,0,30,-20),ll=(-5,10,50,0))),(.82,RD(-.34,.02,low=.62,hr=(-10,-84,-30),sp=(16,8,0),hd=(5,20,0),ra=(40,40,0,40),la=(70,60,0,60),rw=0,lw=0,rl=(50,8,70,0),ll=(40,4,70,0),g=1)),(1.1,RD(-.28,.02,low=.55,hr=(8,-44,-10),sp=(24,-6,0),ra=(50,35,0,40),la=(20,62,0,10),rw=0,lw=0,rl=(62,10,95,0),ll=(35,8,100,0),g=1)),(1.4,RD(-.12,0,low=.34,hr=(26,-6,0),sp=(24,0,0),hd=(-28,0,0),rw=1,lw=1)|{'rf':(.10,.08,0),'lf':(-.30,-.14,0)}),(1.7,RD(-.1,0)|{'rf':(.10,.08,0),'lf':(-.32,-.06,0)})],travel=True,c=[(.48,'rflace',{'in':(0,-4,-2),'out':(0,23,0)})],power=1.2)
# ---------------------------------------------------------------- PASLAR
K=lambda *a,**k: kick('Passing',*a,**k)
K('PassShort','Kısa pas',**IN,wind=18,wk=38,fol=26,open_=8,pw=.45,out=(0,10,.1),tc=.28,end=.7); K('PassGround','Yerden pas',**IN,wind=24,wk=48,fol=32,open_=10,pw=.6,out=(0,14,.1),tc=.32)
K('PassLong','Uzun pas',wind=46,wk=90,fol=70,lb=8,pw=1,out=(0,17,8),tc=.40); K('PassThrough','Ara pas',part='rfin',c=(.14,.60,.03),fr=(6,0,55),wind=30,wk=60,fol=40,pw=.7,out=(2,15,.2),tc=.32)
K('PassLofted','Havadan pas',part='rflace',c=(.08,.60,.02),fr=(20,0,16),wind=34,wk=80,fol=48,lb=10,pw=.75,out=(0,11,7.5)); K('PassHeel','Topuk pası',part='rfheel',c=(.11,.50,.03),fr=(0,0,0),sup=(-.17,.42),extra=heelk,pw=.45,out=(0,-9,.2),tc=.32)
K('PassOneTouch','Tek dokunuş pası',**IN,wind=12,wk=30,fol=20,open_=8,pw=.5,tc=.2,inn=(1,-8,0),out=(-3,11,.2)); K('PassOutside','Ayak dışı pas',**OUTF,wind=20,wk=50,fol=28,fab=18,pw=.5,out=(5,10,.3),tc=.3)
def nolook(k):
    for _,p in k[1:6]: p['hd']=(-6,0,-58)
    return k
K('PassNoLook','Bakmadan pas',part='rfin',c=(.16,.58,.03),fr=(0,0,52),wind=20,wk=45,fol=26,fab=10,pw=.55,extra=nolook,out=(6,10,.2),tc=.32)
add('Passing','PassChest','Göğüs pası',.9,[(0,RD(ra=(20,55,0,40),la=(20,55,0,40))),(.25,RD(0,-.06,low=.17,hr=(-14,0,0),sp=(-22,0,0),hd=(20,0,0),ra=(-20,65,0,35),la=(-20,65,0,35))),(.36,RD(0,.02,low=.11,hr=(-4,0,0),sp=(-4,0,0),hd=(8,0,0),ra=(-10,62,0,40),la=(-10,62,0,40))),(.5,RD(0,.08,low=.1,hr=(10,0,0),sp=(20,0,0),hd=(-16,0,0))),(.9,RD())],c=[(.34,'chest',{'in':(0,-6,-1),'out':(0,6,.6)})],power=.4)
add('Passing','PassHead','Kafa pası',1.0,[(0,RD()),(.2,RD(low=.24,sp=(6,0,0),hd=(0,0,0),ra=(-25,30,0,40),la=(-25,30,0,40))),(.36,RD(0,.04,low=-.16,hr=(-10,0,0),sp=(-20,0,0),hd=(-14,0,0),ra=(40,65,0,45),la=(40,65,0,45))|{'rf':(.14,0,.24),'lf':(-.14,-.05,.24),'rfr':(40,0,8),'lfr':(40,0,-8)}),(.45,RD(0,.08,low=-.18,hr=(4,0,0),sp=(18,0,0),hd=(14,0,0),ra=(-10,60,0,60),la=(-10,60,0,60))|{'rf':(.14,0,.25),'lf':(-.14,-.05,.25),'rfr':(40,0,8),'lfr':(40,0,-8)}),(.64,RD(0,.12,low=.10)|{'rf':(.2,.12,0),'lf':(-.2,.10,0),'rfr':(10,0,8),'lfr':(10,0,-8)}),(.75,RD(0,.12,low=.2)|{'rf':(.2,.12,0),'lf':(-.2,.10,0)}),(1,RD(0,.11)|{'rf':(.2,.12,0),'lf':(-.2,.10,0)})],travel=True,c=[(.45,'head',{'in':(0,-7,-1),'out':(0,10,-1)})],power=.5)
K('PassWall','Duvar pası',part='rfin',c=(.20,.54,.03),fr=(-4,0,40),wind=22,wk=48,fol=30,fab=24,open_=4,pw=.6,out=(9,9,.3),tc=.3)
overhead(1.95,.48,(0,-10,4),(0,-1,-2),'PassBicycle','Passing','Röveşata pası',.8)
K('PassVolley','Havada vole pası',part='rfin',c=(.16,.64,.38),fr=(0,0,62),wind=20,wk=70,fol=40,pw=.6,inn=(0,-5,-2),out=(0,10,1.5),tc=.32)
# ilk kontroller
add('Passing','ControlFoot','Ayakla kontrol',.8,[(0,RD()),(.22,RD(-.10,0,low=.12,hr=(4,-6,0),rw=1)|{'rf':(.20,.32,.09),'rfr':(-10,0,60)}),(.36,RD(-.10,0,low=.14,hr=(8,-6,0))|{'rf':(.19,.14,.05),'rfr':(0,0,62)}),(.55,RD(-.04,0))|{} if 0 else (.55,RD(-.04,0)|{'rf':(.22,.06,.03),'rfr':(0,0,30)}),(.8,RD())],c=[(.24,'rfin',{'in':(0,-9,0),'gr':1,'out':(-.4,.5,0)})],power=.1)
add('Passing','ControlKnee','Dizle kontrol',.9,[(0,RD()),(.28,RD(-.12,0,low=.06,hr=(-6,-5,0),sp=(4,0,0),ra=(20,65,0,30),la=(25,70,0,30),rw=0,rl=(88,8,85,0))),(.40,RD(-.12,0,low=.09,hr=(-4,-5,0),sp=(8,0,0),ra=(20,60,0,30),la=(25,65,0,30),rw=0,rl=(66,8,85,0))),(.65,RD(0,0,rw=1)|{'rf':(.2,.08,0)}),(.9,RD())],c=[(.30,'rth',{'in':(0,-4,-4),'out':(0,1.0,1.2)})],power=.1)
add('Passing','ControlChest','Göğüsle kontrol',.9,[(0,RD()),(.25,RD(0,0,low=.10,hr=(-10,0,0),sp=(-18,0,0),hd=(20,0,0),ra=(10,68,0,35),la=(10,68,0,35))),(.38,RD(0,-.08,low=.17,hr=(-14,0,0),sp=(-26,0,0),hd=(34,0,0),ra=(0,72,0,30),la=(0,72,0,30))),(.6,RD(0,0,low=.14,sp=(14,0,0),hd=(4,0,0))),(.9,RD())],c=[(.28,'chest',{'in':(0,-7,-1),'out':(0,1.0,.8)})],power=.1)
add('Passing','ControlHead','Kafayla kontrol',.9,[(0,RD()),(.28,RD(0,0,low=.07,hr=(-6,0,0),sp=(-10,0,0),hd=(-18,0,0),ra=(15,60,0,40),la=(15,60,0,40))),(.40,RD(0,0,low=.18,hr=(-4,0,0),sp=(-4,0,0),hd=(-14,0,0),ra=(10,60,0,40),la=(10,60,0,40))),(.9,RD())],c=[(.30,'head',{'in':(0,-5,-3),'out':(0,1.1,1.5)})],power=.1)
add('Passing','ControlSole','Tabanla durdurma',.8,[(0,RD()),(.22,RD(-.10,.02,low=.10,hr=(2,-5,0))|{'rf':(.12,.28,.26),'rfr':(-22,0,4)}),(.34,RD(-.08,.03,low=.11,hr=(4,-5,0))|{'rf':(.12,.24,.215),'rfr':(-6,0,4)}),(.52,RD(-.08,.03,low=.11,hr=(4,-5,0))|{'rf':(.12,.22,.215),'rfr':(-6,0,4)}),(.8,RD())],c=[(.34,'rfsole',{'in':(0,-9,0),'gr':1,'out':(0,0,0)})],power=0)
# ---------------------------------------------------------------- TOP SURME (dongu; konum kok uzayinda)
def drib(name,tr,base,touch,off,mirror=None):
    """kosu dongusune top dokunusu ekler. touch: (faz,parca,ayak ek hareketi)"""
    b=CL[base]; g=b['gen']; T=b['dur']
    def G(S,ts):
        C=g(S,ts); C['sp']=C['sp']+np.array([4,0,0]); C['hd']=C['hd']+np.array([8,0,0]); C['hp']=C['hp']+np.array([0,0,-.02])
        for ph,q,dp,dr in touch:
            for i,t in enumerate(ts):
                x=(t/T-ph+.5)%1-.5; w=np.exp(-(x/.045)**2)
                C[q+'f'][i]+=np.array(dp)*w; C[q+'fr'][i]+=np.array(dr)*w
        return C
    add('Dribbling',name,tr,T,gen=G,loop=True,fps=60,vel=b['vel'],keys=[(0,{'fist':.5})],touch=[(ph,q+off[1],off[0]) for ph,q,_,_ in touch])
# sag ayak faz .9'da ileri savrulur (yere basmadan hemen once)
LA=((.0,.0,-.02),(22,0,0))
drib('DribbleRight','Sağ ayakla top sürme','Jog',[(.90,'r',(-.01,.06,.0),(26,0,-4))],(.5,'flace')); drib('DribbleLeft','Sol ayakla top sürme','Jog',[(.40,'l',(.01,.06,.0),(26,0,4))],(.5,'flace'))
drib('DribbleInside','İç ayakla top sürme','Jog',[(.88,'r',(.02,.02,.0),(6,0,52)),(.38,'l',(-.02,.02,.0),(6,0,-52))],(.35,'fin')); drib('DribbleOutside','Dış ayakla top sürme','Jog',[(.90,'r',(-.03,.04,.0),(20,0,-30))],(.45,'fout'))
drib('DribbleSlow','Yavaş top kontrolü','Walk',[(.88,'r',(0,.02,.01),(12,0,30)),(.38,'l',(0,.02,.01),(12,0,-30))],(.3,'fin')); drib('DribbleRun','Koşarak top sürme','Run',[(.90,'r',(0,.04,.0),(30,0,0))],(.7,'flace')); drib('DribbleSprint','Sprintte top sürme','Sprint',[(.91,'r',(0,.05,.0),(34,0,0))],(1.3,'flace'))
add('Dribbling','DribbleTight','Dar alanda top kontrolü',.8,[(0,RD(low=.15)|{'rf':(.16,.02,.05)}),(.1,RD(-.05,0,low=.16,hr=(8,-4,0))|{'rf':(.125,.10,.02),'rfr':(4,0,20)}),(.2,RD(-.03,0,low=.15)|{'rf':(.18,.02,0)}),(.4,RD(0,0,low=.15)|{'lf':(-.16,.02,.05)}),(.5,RD(.05,0,low=.16,hr=(8,4,0))|{'lf':(-.125,.10,.02),'lfr':(4,0,-20)}),(.6,RD(.03,0,low=.15)|{'lf':(-.18,.02,0)}),(.8,RD(low=.15)|{'rf':(.16,.02,.05)})],loop=True,c=[(.1,'rfin',{'gr':1}),(.5,'lfin',{'gr':1}),(.8,'at',{'p':(.035,.15,.11)})])
add('Dribbling','ShieldBall','Rakipten top saklama',1.6,[(0,RD(low=.18,w=.3,hr=(16,-6,0),sp=(14,0,-12),la=(20,82,0,45),ra=(-10,75,0,50))),(.5,RD(.05,0,low=.20,w=.3,hr=(16,4,0),sp=(14,0,8),hd=(-12,0,50),la=(20,82,0,45),ra=(-10,80,0,50))|{'rf':(.16,.24,.215),'rfr':(-4,0,4)}),(.9,RD(-.08,0,low=.20,w=.3,hr=(16,-6,0),sp=(14,0,8),hd=(-12,0,50),la=(20,82,0,45),ra=(-10,80,0,50))|{'rf':(.16,.16,.215),'rfr':(0,0,4)}),(1.6,RD(low=.18,w=.3,hr=(16,-6,0),sp=(14,0,-12),la=(20,82,0,45),ra=(-10,75,0,50)))],c=[(.5,'rfsole',{'gr':1}),(.9,'rfsole',{'gr':1})])
PB=[(0,RD()),(.18,RD(-.09,.02,low=.11,hr=(2,-5,0))|{'rf':(.12,.34,.215),'rfr':(-8,0,2)}),(.42,RD(-.09,-.04,low=.14,hr=(8,-5,0),sp=(18,0,0))|{'rf':(.12,.06,.215),'rfr':(4,0,2)}),(.62,RD(-.02,-.08)|{'rf':(.22,-.10,0)}),(.8,RD(0,-.05)|{'rf':(.22,-.10,0)})]
add('Dribbling','PullBack','Topu geriye çekme',.8,PB,c=[(.18,'rfsole',{'gr':1}),(.42,'rfsole',{'gr':1,'out':(0,-.8,0)})])
add('Dribbling','SoleStop','Topun üzerine basarak durma',1.0,[(0,RD()),(.25,RD(-.10,.02,low=.08,hr=(0,-5,0))|{'rf':(.12,.22,.215),'rfr':(-4,0,2)}),(.8,RD(-.10,.02,low=.07,hr=(-2,-5,0),sp=(2,0,0),ra=(5,30,20,40),la=(5,30,20,40))|{'rf':(.12,.22,.215),'rfr':(-4,0,2)}),(1.0,RD(-.10,.02,low=.07,hr=(-2,-5,0),sp=(2,0,0),ra=(5,30,20,40),la=(5,30,20,40))|{'rf':(.12,.22,.215),'rfr':(-4,0,2)})],c=[(.25,'rfsole',{'gr':1}),(1.0,'rfsole',{'gr':1})])
kick('Dribbling','KnockAhead','Depara kalkarken topu öne açma',**OUTF,wind=12,wk=45,fol=34,pw=.5,out=(0,8,.2),tc=.24,run=True)
