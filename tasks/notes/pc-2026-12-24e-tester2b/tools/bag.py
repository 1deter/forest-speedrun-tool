"""bag.py: when does the meat in the bag go bad, around a replay that is switched"""
import sys; w=sys.argv[1:]; sys.argv=["x","none"]
from hold import *
CL="OverlayPlugin._host._modules[commandline]"; L=Tail()
cmd=lambda s:R_('call %s %s.Execute "%s" true'%(P,CL,s),"wait .2")
t0=time.time()
def s(k):
    q=st("bag"); n=[float(v[0].split()[-1]) for k2,v in q.items() if k2.startswith("bag")]; g=float(q["time"][0]); e=[v[0] for k2,v in q.items() if k2.startswith("effigy")][:1]; print("  %-22s real %5.1f game %7.1f on %s | meat in %s -> bad at %.1f | effigy %s"%(k,time.time()-t0,g,on_(),n[:1]+n[-1:],g+n[0],e))
def wait():
    for _ in range(60):
        if on_(): return
        time.sleep(.2)
R_(*CH,"tab close","select "+ID,"call %s %s._timer.SelectComparison Best"%(P,M))
for way in w:
    print("==",way); R_("restart "+ID,"wait 1",timeout=60); dll(); s("restarted"); time.sleep(3); s("+3")
    cmd("do watch comparison run"); wait(); s("watching"); time.sleep(2); s("+2")
    if way=="switch": cmd("compare last"); time.sleep(2); s("switched")
    esc(); time.sleep(1); s("ESC"); time.sleep(3); s("+3"); cmd("compare best")
logs_(L)
