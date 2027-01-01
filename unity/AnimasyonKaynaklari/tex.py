"""4K dosenebilir PBR dokular: kumas, ten, sac, ayakkabi. Tamamen prosedurel."""
import numpy as np,os
from PIL import Image
from scipy.ndimage import gaussian_filter
O='/home/claude/unity/Assets/Characters/Textures'; os.makedirs(O,exist_ok=True)
N=4096; rng=np.random.default_rng(7); y,x=np.mgrid[0:N,0:N].astype(np.float32)/N
def noise(f,a=1,sx=None,sy=None):
    n=rng.standard_normal((N,N)).astype(np.float32); n=gaussian_filter(n,(sy or f,sx or f),mode='wrap'); return a*n/n.std()
def save(name,h,base,smooth,ao,st,metal=0.):
    gx=(np.roll(h,-1,1)-np.roll(h,1,1))*st; gy=(np.roll(h,-1,0)-np.roll(h,1,0))*st
    l=np.sqrt(gx*gx+gy*gy+1); n=np.stack([-gx/l,gy/l,1/l],-1)*.5+.5
    Image.fromarray((n*255).round().astype(np.uint8)).save(f'{O}/{name}_Normal_4K.jpg',quality=93,subsampling=0)
    Image.fromarray((np.clip(base,0,1)*255).astype(np.uint8)).save(f'{O}/{name}_BaseColor_4K.jpg',quality=90)
    s=np.clip(smooth,0,1)[::2,::2]; a=np.clip(ao,0,1)[::2,::2]; m=np.zeros((N//2,N//2,4),np.uint8); m[...,0]=int(metal*255); m[...,1]=(a*255).astype(np.uint8); m[...,3]=((s*48).round()/48*255).astype(np.uint8)
    Image.fromarray(m).save(f'{O}/{name}_MetallicSmoothnessAO_2K.png',optimize=True)
    Image.fromarray(((1-s)*255).astype(np.uint8)).save(f'{O}/{name}_Roughness_2K.jpg',quality=88); Image.fromarray((a*255).astype(np.uint8)).save(f'{O}/{name}_AO_2K.jpg',quality=88)
# kumas: orgu (V ilmek) dokusu, 96 sutun
c=96; u=x*c; v=y*c*1.25//1*0+y*120; fu=u%1; s_=np.abs(fu-.5)*2; w=(v+.9*s_)%1
loop=np.sin(np.pi*w)**.7*np.sqrt(np.clip(1-(s_*1.02-.5)**2*3.2,0,1)); h=loop*1.0; var=noise(60,.5)
save('Fabric',h*6+noise(1.2,.12),.90+.07*(loop-.6)+.008*var,.22+.06*loop,.62+.38*loop,.55)
# ten: gozenek + ince kirisik
p=noise(3.2,.5)+noise(7,.35); p=np.minimum(p,.6); save('Skin',p*1.1+noise(40,.3),.95+.012*noise(90)+.006*p,.42+.03*noise(30)+.03*p,.93+.05*p,.45)
# sac: dikey teller
q=noise(0,1,sx=1.6,sy=90)+noise(0,.8,sx=5,sy=180)+noise(0,.6,sx=22,sy=400); save('Hair',q*1.5,.86+.06*q,.45+.06*q,.84+.09*q,.5)
# ayakkabi: suni deri + delik deseni
d=np.hypot((x*64)%1-.5,((y*64)+((x*64)//1%2)*.5)%1-.5); hole=np.clip((d-.13)/.06,0,1); g=noise(4,.3)+noise(9,.3); save('Shoe',hole*5+g,.90+.08*hole+.008*g,.52*hole+.12,.55+.45*hole,.4)
# duz (goz, metal, dikis ipi) icin ince yuzey
g=noise(6,.3); save('Plain',g,.97+.004*g,.68+.02*g,.98+.01*g,.15)
os.system(f'du -sh {O}; ls -la {O}')
