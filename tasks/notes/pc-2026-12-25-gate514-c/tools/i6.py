from pm import *
from PIL import Image
W,H=int(sys.argv[1]),int(sys.argv[2]); B='OverlayPlugin._host._modules[settings]._frame.S'
size(W,H); page('open settings keys'); rr('call %s %s.Step -999'%(e2e.PLUGIN,B),'call %s %s.Step %d'%(e2e.PLUGIN,B,int(sys.argv[3])),'wait .3',errors_ok=True); n0=int(sys.argv[3])
G=lambda q:val(rr('get %s %s.%s'%(e2e.PLUGIN,B,q),errors_ok=True)[0])
def keys(): return dict(own)
own={}; bad=[]; ims=[]; last=None; n=0
def read(tag):
    global last
    f=frame(tag); cols={}; clip=None
    for r,ink in f.texts():
        if r.clip[1]<100 or r.clip[3]>=H*0.95 or not r.text.strip(): continue
        if r.anchor=='l': cols.setdefault(round(r.field[0]/ (W/8)),[]).append((ink[1],r.text,ink))
    global pos; pos=[(round(i[0]),round(i[1]),r.text) for r,i in f.texts()]
    out=[]
    for c in sorted(cols):
        cur=None; seq=[]
        for y,t,ink in sorted(cols[c]):
            if t.isupper() and len(t)>3 and t==t.upper(): cur=t; seq.append([t,0])
            else:
                if cur is None: bad.append((tag,'no band over',t)); seq.append(['-',0])
                else:
                    if own.setdefault(t,cur)!=cur: bad.append((tag,t,'under',cur,'was',own[t]))
                    seq[-1][1]+=1
        out.append(' / '.join('%s %d'%tuple(s) for s in seq))
    cut=M.cut(f); 
    if cut: bad.append((tag,'cut',cut[:3]))
    print(tag,'first',G('First'),'off',G('Offset'),'|',' || '.join(out),flush=True); return tuple(out)
n=n0; prev=read('k%d-%d'%(H,n)); shot('k%d-%d'%(H,n),960); ims.append('k%d-%d'%(H,n)); stop=n0+int(sys.argv[4]); ppos=pos
while n<stop:
    if int(G('First'))>=int(G('MaxFirst')): break
    n+=1; rr('call %s %s.Wheel 3'%(e2e.PLUGIN,B),'wait .3',errors_ok=True); s=read('k%d-%d'%(H,n)); changed=s!=prev or pos!=ppos
    if s==prev or n in (3,4): shot('k%d-%d'%(H,n),960); ims.append('k%d-%d'%(H,n))
    if not changed: bad.append((n,'notch changed nothing'))
    prev=s; ppos=pos
ppos=0
print('end' if int(G('First'))>=int(G('MaxFirst')) else 'more','in in',n,'notches; BAD',bad)
shot('k%d-%d'%(H,n),960); ims.append('k%d-%d'%(H,n)); ims=list(dict.fromkeys(ims)); sheet('i6-%d-%d'%(H,n0),*ims[-6:],w=800)
