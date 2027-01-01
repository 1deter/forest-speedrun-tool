def slide(sid,tag,marks=(2,3,5)):
    """RESTART, the wait, then how each one's facing fits the way it goes"""
    mk=r.mark(); g.run("release all","select "+sid,"restart "+sid,timeout=300); r.until("wait",lambda: f.holding(g),60); g.run("wait 2"); w_=against(sid,tag+" wait"); show("   asleep",sum(x_=="sleeping" for n,x_,t,p in w_)); pic(tag+"-wait"); g.run("axis Vertical -1 0.1"); t_=0
    for m_ in marks:
        g.run("wait %g"%m_); t_+=m_; es=enemies(70); ln=["get %s Transform.%s"%(h,k) for h,n,p in es for k in ("position","eulerAngles")]; q=g.run(*ln,"wait 0.25",*ln,errors_ok=True); n_=len(ln); o=[]
        for i in range(len(es)):
            a,b_=nums(q[2*i]),nums(q[n_+1+2*i]); e_=nums(q[n_+2+2*i]); dx,dz=b_[0]-a[0],b_[2]-a[2]; d=(dx*dx+dz*dz)**.5
            o.append("still" if d<0.25 else "%.1f m, %.0f deg off"%(d,turn(math.degrees(math.atan2(dx,dz)),e_[1])))
        show("   %g s:"%t_,o); pic("%s-%d"%(tag,t_))
    show("   log",re.findall(r"\d+ turned as captured|\d+ not spawned|\d+ of \d+ asleep|\d+ woken.*?time\(s\)",r.said(mk)),errs(mk)[:3],"hits taken, health",g.run("get static:TheForest.Utils.LocalPlayer Stats.Health")[0].lines)
import math
