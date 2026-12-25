# Gokyuzunu boyama havasina sokar: 8 dilimli yuvarlak Kuwahara (kenari korur, ayrintiyi duz lekeye cevirir)
import sys; D=sys.argv[1]; sys.path.insert(0,D); import png,numpy as np
a=png.read(sys.argv[2])[...,:3].astype(np.float64)/255; R=float(sys.argv[4])
def pas(a,R):
    P=int(R*2)+2; h,w=a.shape[:2]; p=np.pad(a,((P,P),(0,0),(0,0)),mode='edge'); H=p.shape[0]
    y=np.fft.fftfreq(H)[:,None]*H; x=np.fft.fftfreq(w)[None]*w; r=np.hypot(x,y); th=np.arctan2(y,x); g=np.exp(-(r/R)**2*2)*(r<=R*1.6)
    F=np.fft.rfft2(p,axes=(0,1)); F2=np.fft.rfft2(p*p,axes=(0,1)); num=0; den=0
    for k in range(8):
        d=np.angle(np.exp(1j*(th-k*np.pi/4))); s=np.clip(np.cos(d*2),0,1)**2*(np.abs(d)<np.pi/4); s[0,0]=1; q=g*s; q/=q.sum(); K=np.conj(np.fft.rfft2(q))[...,None]
        m=np.fft.irfft2(F*K,s=(H,w),axes=(0,1)); v=np.maximum((np.fft.irfft2(F2*K,s=(H,w),axes=(0,1))-m*m).sum(2,keepdims=True),0)
        c=1/(1+(255*np.sqrt(v)*.55)**6); num=num+m*c; den=den+c
    return (num/den)[P:-P]
a=pas(pas(a,R),R*.6)
g=a.mean(2,keepdims=True); a=np.clip(g+(a-g)*1.16,0,1)
png.write(sys.argv[3],(a*255+.5).astype(np.uint8)); print(a.shape)
