# Dikissiz okyanus dokusu: ruzgar spektrumundan (JONSWAP benzeri) FFT ile. RG egim, B yukseklik, A kopuk
import sys; D=sys.argv[1]; sys.path.insert(0,D); import png,numpy as np
n=1024; L=64.; g=9.81; rng=np.random.default_rng(11); k1=np.fft.fftfreq(n,L/n)*2*np.pi; kx,ky=np.meshgrid(k1,k1); k=np.hypot(kx,ky); k[0,0]=1
wind=np.array([.35,-1.]); wind/=np.hypot(*wind); U=9.; kp=.40
c=(kx*wind[0]+ky*wind[1])/k; spread=np.where(c>0,c**4,.06*c**2)+.03
P=np.exp(-1.25*(kp/k)**2)*k**-4.*spread*np.exp(-(k*.055)**2); P[0,0]=0
z=(rng.normal(size=(n,n))+1j*rng.normal(size=(n,n)))*np.sqrt(P); f=lambda a:np.fft.ifft2(a).real
h=f(z); s=.30/h.std(); z*=s; h*=s
dx=f(1j*kx/k*z); dy=f(1j*ky/k*z); lam=1.35
jxx=1-lam*f(kx*kx/k*z)*1; jyy=1-lam*f(ky*ky/k*z); jxy=-lam*f(kx*ky/k*z); J=jxx*jyy-jxy**2
# yatay itme: tepeler sivrilir (x = u + lam*D(u); ters cozum yinelemeyle)
X,Y=np.meshgrid(np.arange(n),np.arange(n)); q=n/L
def samp(a,u,v):
    u=u%n;v=v%n;i=np.floor(u).astype(int);j=np.floor(v).astype(int);a1=u-i;b1=v-j;i%=n;j%=n;i2=(i+1)%n;j2=(j+1)%n
    return (a[j,i]*(1-a1)+a[j,i2]*a1)*(1-b1)+(a[j2,i]*(1-a1)+a[j2,i2]*a1)*b1
# kitap isareti: D=-dx => tepeye dogru toplar
u,v=X.astype(float),Y.astype(float)
for _ in range(16): u=.5*u+.5*(X-lam*samp(dx,u,v)*q); v=.5*v+.5*(Y-lam*samp(dy,u,v)*q)
H=samp(h,u,v); print('carpiklik',((h-h.mean())**3).mean()/h.std()**3,'->',((H-H.mean())**3).mean()/H.std()**3)
sx=(np.roll(H,-1,1)-np.roll(H,1,1))*q/2; sy=(np.roll(H,-1,0)-np.roll(H,1,0))*q/2
# kopuk: tepede sikisan su + arkasinda birakilan iz
Jw=samp(J,u,v); fo=np.clip((np.percentile(Jw,9)-Jw)/(np.percentile(Jw,9)-np.percentile(Jw,.5)),0,1)
def bl(a,s): 
    K=np.exp(-.5*(k*s)**2); return np.fft.ifft2(np.fft.fft2(a)*K).real
tr=sum(np.roll(np.roll(fo,int(-wind[0]*t*6),1),int(-wind[1]*t*6),0)*np.exp(-t/4) for t in range(12)); nz=f(np.fft.fft2(rng.normal(size=(n,n)))*np.exp(-(k*.10)**2)*k**.3); nz=(nz-nz.mean())/nz.std(); web=np.exp(-np.abs(nz)*1.6)
F=np.clip(fo*.9+bl(np.clip(tr*.45,0,1),.12)*web*.8,0,1)
print('egim std',sx.std(),sy.std(),'h',H.min(),H.max(),'kopuk',F.mean())
E=lambda a,m:np.clip(a/m*.5+.5,0,1)
im=np.dstack([E(sx,1.6),E(sy,1.6),E(H,1.4),F]); im=(im[::2,::2]+im[1::2,::2]+im[::2,1::2]+im[1::2,1::2])/4
png.write(D+'/Ocean.png',(im*255+.5).astype(np.uint8)); png.write(D+'/oc_v.png',(np.dstack([np.hstack([im[...,i] for i in(0,2,3)])]*3)*255).astype(np.uint8))
