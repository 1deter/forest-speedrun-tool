from r5 import *
def try_(name,pre,i="r5in",n=45,post=()):
    m=mark(); r=R("release all",*pre,"restart "+i,*samp(n),*post,"get %s %s._timer.Status"%(P,M),"get static:UnityEngine.Time timeScale","release all",timeout=60)
    s=rd(r); s0=s[0][1]; mv=next((k for k,(c,p) in enumerate(s) if abs(p[0]-s0[0])+abs(p[2]-s0[2])>.02),None); ck=next((k for k,(c,p) in enumerate(s) if c>0),None)
    print("%-14s first moved at sample %s, clock first >0 at %s; end %s; %s"%(name,mv,ck,s[-1],[said(b) if b.lines else b.error for b in r[-3:-1]]),flush=True); since(m,"hold ended|held after|xception|ttempt")
for k in range(5): try_("W held %d"%k,["axis Vertical 1 6","wait .3"])
for a in ("Jump","Fire1","Crouch","Run","AltFire","Take"): try_(a+" held",["hold %s 6"%a,"wait .3"])
try_("nothing",[],n=20)
try_("W tap",[],n=5,post=["axis Vertical 1 .1"]+samp(20))
try_("three keys",["axis Vertical 1 6","axis Horizontal 1 6","hold Run 6","hold Jump 6","wait .3"])
