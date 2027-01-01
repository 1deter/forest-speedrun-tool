# T-1340 1: F6 makes a spot; the EDIT page
c5=r.shared("05_clock_start"); f=c5.first(r); r.cheats(GodMode=True,NoEnemies=True); r.window(1920,1080); y=c5.on_place(r)
import os
d0=set(os.listdir(e2e.CONFIG/"segments")); g.run("tab close","tp %.1f %.2f %.1f 270"%(f.X,y+.2,f.Z),"wait 1.5"); mk=r.mark(); r.real("key",0,"40",0.06); g.run("wait 1.2"); show("new files",set(os.listdir(e2e.CONFIG/"segments"))-d0,[l[-150:] for l in r.said(mk).splitlines()][-5:]); r.shot("f6")
g.run("tab practice","wait 0.4","set %s %s._page Local"%(e2e.PLUGIN,g.mod("practice")),"wait 0.5"); find("f6-page","EDIT"); show(texts("f6-t")[:60])
