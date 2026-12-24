import sys; sys.argv=["x","none"]
from hold import *
CL="OverlayPlugin._host._modules[commandline]"; L=Tail(); n=[]
cmd=lambda s:print("  /",s,said(R_('call %s %s.Execute "%s" true'%(P,CL,s),"wait .3")[0])[:80])
def zones(n): R_("call static:Zq1 Snap %s/z_%s.txt"%(f.as_posix(),n)); return {l.split("|")[0]:l.split("|")[1:3] for l in (f/("z_%s.txt"%n)).read_text().splitlines()}
R_(*CH,"tab close","select "+ID); a_,b_,c_=None,None,None
seg=[l for l in (e2e.CONFIG/"segments"/"e2e.txt").read_text().splitlines() if l.startswith(("start ","end "))]; A,B=[[float(v) for v in re.findall(r"-?\d+\.\d+",l)] for l in seg[-2:]]
for k,w in enumerate((7,11)):
    m=t.log.mark(); R_("restart "+ID,"wait 1","tp %.2f %.2f %.2f 0"%tuple(A[:3]),"wait %d"%w,"tp %.2f %.2f %.2f 0"%tuple(B[:3]),"wait .5",timeout=60); print("finished",t.log.wait(r"finished in (\S+)",m,20,"finish").group(1))
R_("restart "+ID,"wait 1",timeout=60); dll(); R_("call %s %s._timer.SelectComparison Best"%(P,M)); a=st("D_a"); za=zones("a"); cmd("do watch comparison run")
for _ in range(60):
    if on_(): break
    time.sleep(.25)
time.sleep(2); R_("shot D_play"); print("on",on_(),"length",G.get(P,C+".Duration")); cmd("compare last"); time.sleep(3); print("on",on_(),"length",G.get(P,C+".Duration")); R_("shot D_switch"); b=st("D_b"); diff(a,b)
esc(); time.sleep(1.5); e=st("D_e"); print("after, on",on_()); diff(a,e); zb=zones("e"); print("zones differ",sum(za.get(k)!=v for k,v in zb.items()),"of",len(zb)); time.sleep(4); q=st("D_f"); diff(e,q); sheet(["D_play","D_switch"],"seam_d.jpg",w=800,c=2); logs_(L)
