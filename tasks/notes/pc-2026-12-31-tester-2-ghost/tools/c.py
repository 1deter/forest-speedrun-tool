# T-2834 step 4: only the host skips and leaves by F7 at their control; the teammate sits in the plane 8 s longer, then skips
from watch import *
tag=sys.argv[1]
h.do("call %sStartNewGame F7 Normal planecrashPos1"%RM); rejoin(); a=marks(tag); C.begin(h,print); S={}
def hostgo(): h.run("press Jump 3"); S["skip"]=1
def f7(): h.do("call %sStartNewGame F7 Normal planecrashPos1"%RM); S["f7"]=time.time(); print("host left; teammate's view then:",j.get(LP,"Inventory.CurrentView"))
print(watch(tag,a[1],130,6,[(lambda k,v,c: v=="PlaneCrash" and k>16 and planes(), hostgo),
 (lambda k,v,c: "skip" in S and re.search("the host's control",h.log_since(a[0])), f7),
 (lambda k,v,c: "f7" in S and time.time()-S["f7"]>8 and v=="PlaneCrash", lambda:j.run("press Jump 3"))]))
say(h,a[0],"Co-op run|Run mode: attempt",8); say(j,a[1],"Co-op run|Run mode: attempt|xception",8)
