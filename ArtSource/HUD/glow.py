# Secili vurusun isiklari: python3 glow.py <cikti klasoru>
#   Rays: bilgi panelindeki ikonun arkasinda donen isinlar.  SelectGlow: secili butonun cevresindeki isik.
import os,sys; sys.path[:0]=[os.path.join(os.path.dirname(os.path.abspath(__file__)),'../Backdrop')]; import png,numpy as np
def grid(n): y,x=np.mgrid[0:n,0:n]; return (x+.5)/n*2-1,1-(y+.5)/n*2
def ss(a,b,t): q=np.clip((t-a)/(b-a),0,1); return q*q*(3-2*q)
def save(n,a,c0,c1,k):
    c=np.array(c0)*(1-k[...,None])+np.array(c1)*k[...,None]; png.write(f'{sys.argv[1]}/{n}.png',(np.clip(np.dstack([c,a]),0,1)*255+.5).astype(np.uint8))
x,y=grid(448); r=np.hypot(x,y); an=np.arctan2(y,x)/(2*np.pi)*12; f=np.abs((an%1)-.5)*2                    # 12 isin, 0 = isinin ortasi
w=np.where(np.floor(an)%2==0,.52,.40); reach=np.where(np.floor(an)%2==0,1.,.84); soft=.035/np.maximum(r,.12); beam=1-ss(w-soft,w+soft,f)
a=beam*.62*(1-ss(.30,1.,r/reach)); core=np.exp(-(r/.40)**2)*.80; a=np.maximum(a,0)+core*(1-a); a*=1-ss(.93,1.,r)
save('Rays',a,(1,.66,.16),(1,.93,.62),np.exp(-(r/.42)**2))
x,y=grid(384); k=384/2/125; p=4.2; X,Y=np.abs(x)*k,np.abs(y)*k*1.0275; d=(X**p+Y**p)**(1/p)                 # Tray'in dis hatti: d = .896
e=(d-.896); a=np.where(e<0,ss(-.10,-.02,e),np.exp(-(e/.17)**2)*.95); a*=1-ss(.90,1.,np.maximum(np.abs(x),np.abs(y)))
save('SelectGlow',a,(1,.72,.16),(1,.95,.62),np.exp(-(e/.07)**2))
