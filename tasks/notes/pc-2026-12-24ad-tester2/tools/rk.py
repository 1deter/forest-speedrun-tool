from r5 import *
import threading
import g as _g; sys.path.insert(0,_g.R+"/scripts"); import sendinput as si
SC=dict(E=0x12,W=0x11,A=0x1e,S=0x1f,SH=0x2a,F7=0x41,F2=0x3c,ESC=1,SP=0x39,F9=0x43,F6=0x40,F8=0x42)
HK="OverlayPlugin._host._hotkeys._bindings"
def bidx(name):
    if not _B: _B.extend(str(said(q)) if q.lines else "" for q in R(*["get %s %s[%d].Id"%(P,HK,i) for i in range(83)]))
    return next(i for i,v in enumerate(_B) if name in v)
_B=[]
def bind(name,key):
    i=bidx(name); R('set %s %s[%d].Entry.Value %s'%(P,HK,i,key)); print("bound",name,g(HK+"[%d].Entry.Value"%i),flush=True)
def front():
    for _ in range(5):
        if si.bring_to_front() and si.game_focused(): return True
        time.sleep(.5)
    print("NO FOCUS"); return False
def keys(seq):
    """seq: (time s, key, down) from now"""
    t0=time.perf_counter()
    for w,k,d in sorted(seq):
        while time.perf_counter()-t0<w: time.sleep(.001)
        if not si.game_focused(): print("lost focus"); si.key(SC[k],True); continue
        si.key(SC[k],not d)
def with_keys(seq,lines,lead=0.0,timeout=60):
    th=threading.Thread(target=keys,args=(seq,)); th.start(); time.sleep(lead); r=R(*lines,timeout=timeout); th.join(); return r
def verdict(name,s,st,lim=.02):
    s0=s[0][1]
    # free with no clock = moved while clock 0 
    j=max(range(1,len(s)),key=lambda k:abs(s[k][1][0]-s[k-1][1][0])); 
    bad=[k for k in range(max(j+1,1),len(s)) if s[k][0]==0 and abs(s[k][1][0]-s[k-1][1][0])>lim]
    print("%-18s clock %.3f -> %.3f x %.2f -> %.2f free without clock: %d | %s"%(name,s[0][0],s[-1][0],s[0][1][0],s[-1][1][0],len(bad),st),flush=True)
def state(): return " ".join(str(v).split("= ")[-1][:60] for v in z("get %s %s._timer.Status"%(P,M),"get static:UnityEngine.Time timeScale",show=False))
def up(): [si.key(SC[k],True) for k in ("W","A","SH","E","SP","F7","ESC")]
