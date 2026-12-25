import zlib,struct,numpy as np
def read(p):
    d=open(p,'rb').read(); i=8; idat=b''
    while i<len(d):
        n,=struct.unpack('>I',d[i:i+4]); t=d[i+4:i+8]; c=d[i+8:i+8+n]; i+=12+n
        if t==b'IHDR': w,h,bd,ct=struct.unpack('>IIBB',c[:10])
        if t==b'IDAT': idat+=c
    ch={2:3,6:4,0:1}[ct]; bp=ch*bd//8; r=zlib.decompress(idat); st=w*bp; out=np.zeros((h,st),np.uint8); prev=np.zeros(st,np.uint8)
    for y in range(h):
        f=r[y*(st+1)]; l=np.frombuffer(r,np.uint8,st,y*(st+1)+1).copy()
        if f==2: l+=prev
        elif f:
            L=l.tolist(); P=prev.tolist()
            for x in range(st):
                a=L[x-bp] if x>=bp else 0; b=P[x]; c=P[x-bp] if x>=bp else 0
                if f==1:v=a
                elif f==3:v=(a+b)>>1
                else:
                    q=a+b-c;pa=abs(q-a);pb=abs(q-b);pc=abs(q-c); v=a if pa<=pb and pa<=pc else (b if pb<=pc else c)
                L[x]=(L[x]+v)&255
            l=np.array(L,np.uint8)
        out[y]=l; prev=l
    a=out.reshape(h,w,ch,bd//8)[...,0]; return a
def write(p,a):
    h,w,c=a.shape; raw=b''.join(b'\0'+a[y].tobytes() for y in range(h))
    k=lambda t,d:struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
    open(p,'wb').write(b'\x89PNG\r\n\x1a\n'+k(b'IHDR',struct.pack('>IIBBBBB',w,h,8,{4:6,3:2}[c],0,0,0))+k(b'IDAT',zlib.compress(raw,9))+k(b'IEND',b''))
