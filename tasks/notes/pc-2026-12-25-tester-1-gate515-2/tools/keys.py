# every notch of a scrolled page in one bridge call: python keys.py W H "line" tag scroll-module [back]
from pm import *
W,H,line,tag,mod=int(sys.argv[1]),int(sys.argv[2]),sys.argv[3],sys.argv[4],sys.argv[5]
B='OverlayPlugin._host._modules[%s]._frame.S'%mod; P=e2e.PLUGIN
G=lambda q:val(rr('get %s %s.%s'%(P,B,q),errors_ok=True)[0])
def sweep(dirn,tag):
    n=int(G('MaxFirst')); L=[]; names=[]
    for i in range(n+1):
        nm='%s-%02d'%(tag,i); p=(OUT/(nm+'.tsv')); p.unlink(missing_ok=True); names.append(nm)
        if i: L+=['call %s %s.Wheel %d'%(P,B,dirn),'wait 0.12']
        L+=['call %s Arm'%PR,'wait 0.15','call %s Save "%s"'%(PR,p.resolve().as_posix()),'get %s %s.First'%(P,B),'get %s %s.Offset'%(P,B)]
    b=many(L); f=[val(x) for x in b if x.cmd.endswith('.First')]; o=[val(x) for x in b if x.cmd.endswith('.Offset')]
    return [(nm,M.read(OUT/(nm+'.tsv')),a,c) for nm,a,c in zip(names,f,o)]
def rows(f):
    """columns: {x group: [(top, text, band?)]} of the scrolled frame"""
    cols={}
    for r,ink in f.texts():
        if r.clip[1]<100 or r.clip[3]>=H*0.95 or not r.text.strip(): continue
        if r.anchor=='l': cols.setdefault(round(r.field[0]/(W/8)),[]).append((round(ink[1]),r.text,round(ink[3])))
    return {c:sorted(v) for c,v in cols.items()}
def check(sw,own):
    bad=[]; prev=None
    for nm,f,a,o in sw:
        cols=rows(f); line=[]
        for c in sorted(cols):
            cur=None; seq=[]
            for y,t,y2 in cols[c]:
                if t.isupper() and len(t)>3:
                    if seq and seq[-1][1]==0 and len(seq)>1: bad.append((nm,'band alone',seq[-1][0]))
                    cur=t; seq.append([t,0])
                elif cur is None: bad.append((nm,'no band over',t)); seq.append(['-',0])
                else:
                    if own.setdefault((c,t),cur)!=cur: bad.append((nm,t,'under',cur,'was',own[(c,t)]))
                    seq[-1][1]+=1
            if len(cols[c])>3 and seq[-1][1]==0: bad.append((nm,'ends on a band alone',seq[-1][0]))
            if len(cols[c])>3: line.append(' / '.join('%s %d'%tuple(s) for s in seq)+' (foot %d)'%cols[c][-1][2])
        ct=M.cut(f)
        if ct: bad.append((nm,'cut',ct[:3]))
        pos=[(round(i[0]),round(i[1]),r.text) for r,i in f.texts()]
        if pos==prev: bad.append((nm,'notch changed nothing'))
        prev=pos; print(nm,'first',a,'off',o,'|',' || '.join(line),flush=True)
    return bad
if __name__=='__main__':
    size(W,H); page(line); rr('call %s %s.Step -999'%(P,B),'wait .3',errors_ok=True); own={}
    d=sweep(3,tag); shot(tag+'-end',1280); bad=check(d,own); print('MaxFirst',G('MaxFirst'),'at',G('First'))
    if len(sys.argv)>6: u=sweep(-3,tag+'u'); print('--- back up'); bad+=check(u,own); print('at',G('First'))
    print('BAD',bad)
