import sys; D=sys.argv[1]; sys.path.insert(0,D); import png,numpy as np
a=png.read(D+'/sky/strip.png')[...,:3].astype(np.float64)/255; h,w=a.shape[:2]; print(a.shape,a[-1].mean(0),a[0].mean(0))
lum=a.mean(2,keepdims=True); white=np.clip((a.min(2,keepdims=True)/np.maximum(a.max(2,keepdims=True),.01)-.62)/.3,0,1)
t=np.array([.80,1.045,1.075])*(1-white)+np.array([1.03,1.035,1.03])*white; a=a*t; a=np.clip(a,0,1)**.86
y=np.linspace(1,0,h)[:,None,None]  # 1 ust
hz=np.exp(-y*9)*.55; a=a*(1-hz)+np.array([.80,.895,.945])*hz
png.write(D+'/Sky.png',(np.clip(a,0,1)*255+.5).astype(np.uint8))
g=np.zeros((128,8,4)); yy=(np.arange(128)[::-1]+.5)/128; al=np.where(yy>.3,np.exp(-((yy-.3)/.25)**2),np.exp(-((.3-yy)/.10)**2)); al-=al.min(); al[0]=al[-1]=0; g[...,:3]=1; g[...,3]=al[:,None]; png.write(D+'/Haze.png',(g*255+.5).astype(np.uint8))
