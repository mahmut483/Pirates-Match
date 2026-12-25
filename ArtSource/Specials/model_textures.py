import numpy as np, zlib, struct, sys
OUT=sys.argv[1]
def png(n,im):
    im=(np.clip(im,0,1)*255+.5).astype(np.uint8); raw=b''.join(b'\0'+r.tobytes() for r in im); ck=lambda t,b: struct.pack('>I',len(b))+t+b+struct.pack('>I',zlib.crc32(t+b))
    open(OUT+'/'+n,'wb').write(b'\x89PNG\r\n\x1a\n'+ck(b'IHDR',struct.pack('>IIBBBBB',im.shape[1],im.shape[0],8,6,0,0,0))+ck(b'IDAT',zlib.compress(raw,9))+ck(b'IEND',b''))
hx=lambda h:np.array([(h>>16&255)/255,(h>>8&255)/255,(h&255)/255])
N=256; im=np.zeros((N,N,4)) # row 0 = top (v=1); alpha = metal
SW=[(0x2B2575,0),(0xFFB21A,1),(0xFFF0D2,0),(0x1B1738,0),(0xC98544,0),(0xEB2232,0),(0x322B8A,0),(0xE58A0C,1)]
for i,(c,m) in enumerate(SW): im[:N//2,i*32:(i+1)*32]=[*hx(c),m]
# second row (v=.625): orange amber ruby sun leaf sea pearl navy
for i,(c,m) in enumerate([(0xFF7414,0),(0xD9540C,0),(0xF0243C,0),(0xFFC01C,0),(0x35C63E,0),(0x2590FF,0),(0xF4F6FF,0),(0x2A2F86,0)]): im[N//4:N//2,i*32:(i+1)*32]=[*hx(c),m]
y,x=np.mgrid[0:N//2,0:N]; u=(x+.5)/N; v=.5-(y+.5)/N
ph=(u*5+(v-.02)*2.2+.25)%1; w=np.clip((.25-np.abs(ph-.5))*N/5/1.2+.5,0,1)[...,None]
im[N//2:]=np.concatenate([hx(0xFFF3DC)*(1-w)+hx(0xEE2233)*w,np.zeros((N//2,N,1))],-1); png('SpecialColors.png',im)
# matcap: r tone, g highlight, b rim, a metal tone   (light from above, two soft boxes, floor bounce)
y,x=np.mgrid[0:N,0:N]; nx=((x+.5)/N*2-1)/.96; ny=-((y+.5)/N*2-1)/.96; r=np.sqrt(nx*nx+ny*ny); k=np.maximum(r,1)
nx,ny=nx/k,ny/k; nz=np.sqrt(np.maximum(0,1-nx*nx-ny*ny))
ss=lambda a,b,t: (lambda q:q*q*(3-2*q))(np.clip((t-a)/(b-a),0,1))
key=np.clip(nx*-.18+ny*.55+nz*.72,0,1); tone=.20+.62*key**1.15-.22*(1-nz)**2.4+.13*np.clip(-ny,0,1)**2*(1-nz)
rx,ry,rz=2*nz*nx,2*nz*ny,2*nz*nz-1
def soft(cx,cy,w,h,f,rot=0.):
    c,s=np.cos(rot),np.sin(rot); a,b=(rx-cx)*c+(ry-cy)*s,-(rx-cx)*s+(ry-cy)*c
    return np.exp(-(np.maximum(np.abs(a)-w,0)**2+np.maximum(np.abs(b)-h,0)**2)/(f*f))
spec=np.clip(1.0*soft(-.52,.66,.15,.045,.085,.55)+.42*soft(.60,.60,.06,.03,.10,-.6),0,1)
rim=ss(.62,.96,r)*(.35+.65*ss(-.2,.9,ny))*.8+ss(.70,.97,r)*ss(.2,.95,-ny)*.28
met=.26+.60*ss(-.25,.75,ny*.8+nz*.35)-.22*ss(.55,1.,r)+.30*np.exp(-((ny-.42)/.16)**2)-.16*np.exp(-((ny+.12)/.17)**2)+.22*np.exp(-((ny+.62)/.16)**2)
png('ToyMatcap.png',np.stack([np.clip(tone,0,1),spec,np.clip(rim,0,1),np.clip(met,0,1)],-1))
# super bomb: glossy red body, dark blue belt
im[:N//2]=0
for i,(c,m) in enumerate([(0xE8132C,0),(0xFFB21A,1),(0xFFF0D2,0),(0x34365A,0),(0xE09A66,0),(0xEB2232,0),(0x34365A,0),(0xE58A0C,1)]): im[:N//2,i*32:(i+1)*32]=[*hx(c),m]
png('SuperBombColors.png',im)
# its matcap: one large soft light, deep underside, faint bounce at the bottom edge
lit=np.clip(nx*-.20+ny*.62+nz*.62,-1,1); tone=.10+.80*ss(-.45,.95,lit)-.12*(1-nz)**3
glow=.34*np.exp(-(((nx+.10)/.40)**2+((ny-.50)/.27)**2))+.75*soft(-.50,.70,.10,.03,.10,.55)+.16*ss(.80,.97,r)*ss(.0,.9,ny)
bounce=ss(.78,.99,r)*ss(.1,.9,-ny)*.55+ss(.75,.98,r)*ss(-.3,.8,ny)*.5
png('SuperMatcap.png',np.stack([np.clip(tone,0,1),np.clip(glow,0,1),np.clip(bounce,0,1),np.clip(met,0,1)],-1))
