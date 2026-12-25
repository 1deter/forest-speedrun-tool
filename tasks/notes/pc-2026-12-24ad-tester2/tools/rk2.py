from rk import *
from collections import Counter
part=A0[0]; C_=Counter()
ST_="get %s %s._timer.Status"%(P,M); EL="get %s %s._timer.Run.Recorder.Elapsed"%(P,M)
def samp3(n): return [ST_,EL,"player"]*n
def rd3(bs):
    o=[]; a=c=None
    for b in bs:
        if b.cmd==ST_: a=b.lines[0].split('= ')[-1][1:14]
        elif b.cmd==EL: c=float(e2e.parse_value(b.lines[0]).split()[0])
        elif b.cmd=="player": o.append((a,c,float(re.search(r"\((-?[\d.]+)",b.lines[0]).group(1))))
    return o
def one(name,seq,lead,i="r5a",n=45,show=False):
    R("restart "+i,"waitidle 10","wait .2"); r=with_keys(seq,samp3(n),lead); s=rd3(r)
    j=max(range(1,len(s)),key=lambda k:s[k][2]-s[k-1][2])   # the placement back
    a=s[j+1:]; bad=[q for p_,q in zip(a,a[1:]) if q[1]==0 and "finish" not in q[0] and abs(q[2]-p_[2])>.02]
    w="waits" if s[-1][0].startswith("restarted") else s[-1][0].split()[0]; C_[w+(" BAD" if bad else "")]+=1
    print("  %-26s back at sample %d (+%.1f m) then %s%s"%(name,j,s[j][2]-s[j-1][2],w," BAD %s"%bad[:3] if bad else ""),"clock %.2f ts %s"%(s[-1][1],said(R("get static:UnityEngine.Time timeScale")[0]).split("= ")[-1][:5]),[q for q in s[::9]] if show else "",flush=True)
if __name__=="__main__":
    y=gy(X,Z); sp="%s %.2f -693 270 0"%(X,y+2.1); front(); R("release all","tab close","select r5a","set %s %s._autoRestart.Value false"%(P,M)); m=mark()
    try:
        if part=="auto":
            R("set %s %s._autoRestart.Value true"%(P,M)); lo=float(A0[1])
            for k in range(12): T_=lo+k*.012; one("let go %.3f"%T_,[(0,"W",1),(T_,"W",0)],.3)
            if lo>.6: one("held through",[(0,"W",1),(2.0,"W",0)],.3,n=70,show=True)
        if part=="key":
            for k in range(12): one("W let go %d ms after E"%(k*12),[(0,"W",1),(.15,"E",1),(.21,"E",0),(.15+k*.012,"W",0)],.05)
        if part=="near":
            spot("r5n","%s %.2f -693 270 0"%(X,y+2.1),"event first-input","box 225 74 -693 3 60 60"); R("select r5n")
            for k in range(8): one("near: W let go %d ms after"%(k*15),[(0,"W",1),(.2,"E",1),(.26,"E",0),(.2+k*.015,"W",0)],.1,i="r5n")
    finally: up(); R("set %s %s._autoRestart.Value false"%(P,M))
    print(dict(C_)); since(m,"xception|Leave|hold ended .(?!Input)")
