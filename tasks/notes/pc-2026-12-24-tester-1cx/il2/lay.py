import struct,re,sys
d=open("C:/Program Files (x86)/Steam/steamapps/common/The Forest/TheForest_Data/globalgamemanagers",'rb').read()
i=-1; M=None
while 1:
    i=d.find(struct.pack('<I',32),i+1)
    if i<0: break
    if i+132>len(d): break
    m=struct.unpack_from('<32I',d,i+4)
    if len(set(m))>4 and all(((m[a]>>b)&1)==((m[b]>>a)&1) for a in range(32) for b in range(32)): M=m; print('matrix at',i,'before:',d[i-48:i].hex())
j=d.find(b'TransparentFX'); s=d.rfind(b'Default\0',0,j)-4; n,p=[],s
for k in range(32):
    l=struct.unpack_from('<I',d,p)[0]; n.append(d[p+4:p+4+l].decode()); p+=4+((l+3)//4)*4
for a in range(32): print(a,n[a] or '-', 'meets all' if M[a]==0xffffffff else 'not: '+', '.join('%d %s'%(b,n[b]) for b in range(32) if not (M[a]>>b)&1 and n[b]) if bin(M[a]).count('1')>16 else 'only: '+', '.join('%d %s'%(b,n[b]) for b in range(32) if (M[a]>>b)&1))
