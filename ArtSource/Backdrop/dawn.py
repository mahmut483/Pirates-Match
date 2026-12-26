# Gokyuzu ogleden sabaha: python3 dawn.py <Sky.png> <cikti>   (skytoon.py'nin ciktisina uygulanir)
import os,sys; sys.path[:0]=[os.path.dirname(os.path.abspath(__file__))]; import png,numpy as np
a=png.read(sys.argv[1])[...,:3].astype(np.float64)/255; h,w=a.shape[:2]; y=np.linspace(1,0,h)[:,None,None]   # 1 ust, 0 ufuk
mx=a.max(2,keepdims=True); mn=a.min(2,keepdims=True); sat=(mx-mn)/np.maximum(mx,.01); lum=a@np.array([.3,.59,.11]); lum=lum[...,None]
cloud=np.clip((.40-sat)/.24,0,1)*np.clip((lum-.45)/.2,0,1); cloud=cloud*cloud*(3-2*cloud)
def ramp(p):   # ufuktan yukari renk duraklari
    k=[q[0] for q in p]; return np.stack([np.interp(y[...,0],k,[((q[1]>>s)&255)/255 for q in p]) for s in(16,8,0)],-1)
sky=ramp([(0,0xFFCDA2),(.12,0xFFBE95),(.30,0xFBAA86),(.60,0xF4977A),(1,0xEC8670)])   # tek renk: kizil safak, yukari dogru azicik koyulur
var=np.clip(lum/np.maximum(np.median(lum,axis=1,keepdims=True),.05),.95,1.07)
air=sky*(1+(var-1)*.5)
# bulut: isik alan yuz krem, golge yuzu gul
t=np.clip((lum-.58)/.40,0,1); lit=np.array([1,.90,.78]); shade=np.array([.90,.63,.57]); puff=(shade*(1-t)+lit*t)*np.clip(1+(lum-.78)*.35,.88,1.06); far=np.exp(-y*5.5)*.62; puff=puff*(1-far)+sky*far
o=air*(1-cloud)+puff*cloud; png.write(sys.argv[2],(np.clip(o,0,1)*255+.5).astype(np.uint8))
