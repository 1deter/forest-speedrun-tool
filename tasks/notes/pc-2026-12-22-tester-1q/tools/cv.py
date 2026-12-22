"""cv.py plain|esc : a cave spot, then the surface spot, counts over the next 30 s"""
import sys; ARGV=list(sys.argv); exec(open("w1.py").read().split("made=[]")[0]); TAGP="cv"
from bb import MC
def c(): return "/".join(re.findall(r"Count = (\d+)",R(["get %s%s.Count"%(MC,k) for k in("activeCannibals","activeBabies")])))
for how in ARGV[1:]:
    R(["tab close","restart zzpan","wait 5"]); o=["cave "+c()]; p=pos(); R(["restart zzzn"]); t0=time.time()
    if how=="esc": time.sleep(5); w("zzt119w",2.5); key(ESC); o.append("esc at %.0f"%(time.time()-t0))
    while time.time()-t0<26: o.append("%.0f: %s"%(time.time()-t0,c())); time.sleep(1.5)
    print(how,o,"\n  "+"\n  ".join(x[:200] for x in log(p,"nemyKeeper|xception|annibal|SetupHold|mutant")[-12:]),flush=True)
