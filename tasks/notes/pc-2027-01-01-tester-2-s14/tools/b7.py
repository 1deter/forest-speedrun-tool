import json,threading
r.window(1440,1080); h.to(r,"values")
def keep(s_): return {k_:s_[k_] for k_ in ("left","right","top","bottom","wh")}
th=threading.Thread(target=lambda: r.real("drag",0.1,30,48,700,500,3)); th.start(); time.sleep(1.5)
for k_ in range(3): r.shot("pull%d"%k_); show([round(float(v)) if v else v for v in re.findall(r"-?\d+\.?\d*",g.get("static:UnityEngine.Input","mousePosition"))])
th.join(); g.run("wait 0.3"); pic("pulled"); s1=keep(sh_("ShowSpeed")); show("pulled value, its card",s1,"text",find("pulled2","SPEED")); json.dump(s1,open("C:/ForestCopies/mh/ShowSpeed.json","w"))
h.to(r,"values"); r.real("click",0.1,71,288); r.real("click",0.1,71,323); r.real("click",0.1,71,357); g.run("wait 0.5"); pic("s8")
for q in ("ShowRunDelta","ShowNextSplit","ShowLastTime"): show(q,sh_(q))
show(errs(mk),round(time.time()-t0))
