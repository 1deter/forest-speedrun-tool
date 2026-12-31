t0=time.time()
W=e2e.ROOT/"tests"/"rounds"/"19_in_the_world.py"; w19=P.load_file(W,"r19h")
y=w19.ready(r); r.window(*m.BIG)
pf=None
import glob
show("paint folder", G("paint","_folder")); 
fold=e2e.CONFIG
from pathlib import Path as PP
fold=PP(G("paint","_folder")); fold.mkdir(parents=True,exist_ok=True)
pfile=fold/(w19.SPOT+".txt")
X=r.load("08_first_move")
lines=["stroke 0 0.1"]+["%.2f %.2f %.2f 0 1 0"%(X.X+30+(i%170)*0.1,y+0.05,X.Z+30+(i//170)*0.1) for i in range(29990)]
r.g.run("select "+w19.OTHER if hasattr(w19,"OTHER") else "wait 0.1")
pfile.write_text("\n".join(lines),encoding="utf-8")
ids=[l for l in r.g.run("spots")[0].lines][:4]; show(ids)
r.g.run("select none","wait 0.5",errors_ok=True); r.g.run("select "+w19.SPOT,"wait 1")
show("dots",G("paint","Current.Count"))
w19.bind(r,"paint.paint","K")
r.g.run("go "+w19.SPOT,"wait 6"); r.real("move",0,20,0,30,0.02)
mk=r.mark()
import threading
h=threading.Thread(target=lambda: r.real("key",0.2,"25",2.5)); h.start(); time.sleep(0.5)
r.real("move",0,40,20,0,0.03); h.join(); r.g.run("wait 0.3"); show(r.folder/(r.shot("paintfull")+".png")); show("dots",G("paint","Current.Count"))
K("3c",0.1); r.shot("paintfull-f2"); r.g.run("wait 2.5"); r.shot("paintfull-later"); show("page",G("settings","_page"))
show(r.said(mk)[-900:])
clk("cap","K"); r.g.run("wait 2.5"); r.shot("cap-later"); show("page",G("settings","_page"))
show("s",round(time.time()-t0))
