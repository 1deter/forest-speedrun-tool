# step 4: only the host skips the plane and leaves at control; the teammate still sits in the plane
from s3 import *
real(h,"key",0.3,"41",0.08); rejoin()
a=marks("s4"); C.begin(h,print)
C.until("the host's world",60,lambda:C.world(h)); C.until("the second world",90,lambda:C.world(j))
C.until("both in the plane",60,lambda:all(s.get("static:Clock","planecrash")=="True" for s in (h,j))); time.sleep(1); h.do("press Jump 3")
print("host",(logwait(h,a[0],r"Co-op run: the host's control[^\n]*",50) or "")[:60])
print("teammate has control:",bool(re.search("a teammate's control",j.log_since(a[1]))),"view",j.get(LP,"Inventory.CurrentView"))
t=time.time(); real(h,"key",0.2,"41",0.08)
for k in (4,9): 
    time.sleep(max(0,k-(time.time()-t))); pic("s4-%d"%k,(j,)); print("%.0f s, view %s, line: %s"%(time.time()-t,j.get(LP,"Inventory.CurrentView"),logwait(j,a[1],r"Co-op run: (the host left|the lobby's data)[^\n]*",0.1)))
