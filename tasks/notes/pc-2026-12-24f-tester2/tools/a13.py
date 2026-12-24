from n import *
m=t.log.mark(); e2e.load_slot(t,5); go("tab close",q=True); L=[]
for i,c in enumerate(["start or stop free timer","split free timer","undo free timer split","undo free timer split","start or stop free timer","reset free timer"]): L+=typ("do "+c)+["wait .4","shot i%d"%(i+1)]
go(*L,q=True,timeout=80); pic(*["i%d"%i for i in range(1,7)],cols=3,w=640,out="ft"); print("\n".join(l for l in notes(m) if "opened" not in l))
