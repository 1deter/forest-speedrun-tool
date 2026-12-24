from n import *
M=P+" OverlayPlugin._host._modules[practicerun]"; m=t.log.mark(); hk=P+" OverlayPlugin._host.Hotkeys"
def nm(l): return [(a.split('"')[0],b.split('"')[0]) for a,b in rows(l)]
F=P+" OverlayPlugin._host._ctx.Features"
go("call %s.Change Paint false"%F); x=nm("do "); print("paint off: undo paint listed",any("paint" in a for a,b in x),len(x)); go("call %s.Change Paint true"%F); print("on again",len(nm("do ")))
go("call %s._bindings[30].Set None F10"%hk); print([a for a in nm("do ") if "comparison" in a[0]])
go("call %s._bindings[30].Set None None"%hk); print([a for a in nm("do ") if "comparison" in a[0]])
go("get %s._timer.Status"%M,"tab close")
L=[]
for i,c in enumerate(["start or stop free timer","split free timer","undo free timer split","undo free timer split","start or stop free timer","reset free timer"]): L+=typ("do "+c)+["wait .5","shot i%d"%(i+1)]
go(*L,q=True,timeout=80)
go(*typ("do show or hide hud"),"shot i7",*typ("do show or hide hud"),"shot i8",*typ("do show or hide hud",stay=True),"get %s.PanelOpen"%CL,"shot i9",*typ("do show or hide hud"),q=True)
pic(*["i%d"%i for i in range(1,10)],cols=3,w=640); print("\n".join(notes(m)))
