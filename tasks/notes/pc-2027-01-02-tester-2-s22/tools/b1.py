GR="static:TheForest.Utils.Scene HudGui.Grid"; UW="static:ForestOverlay.Game.UiWatch"; FR="get static:UnityEngine.Time frameCount"; RT="get static:UnityEngine.Time realtimeSinceStartup"
res={"lines":[],"reader off":[],"no lines":[]}
def put_(k): g.run("call %s.gameObject.SetActive %s"%(GR,"false" if k=="no lines" else "true"),"set %s _off %s"%(UW,"true" if k=="reader off" else "false"),"wait 0.6")
def go(r_,out):
    out["before"]=S.value(g.run("get %s _off"%UW)[0])
    for i in range(5):
        for k in (["lines","reader off","no lines"] if i%2==0 else ["no lines","reader off","lines"]):
            put_(k); q=g.run(FR,RT,"wait 4",FR,RT,timeout=30); v=[S.number(q[j]) for j in (0,1,3,4)]; res[k].append(round(1000*(v[3]-v[1])/(v[2]-v[0]),3))
            if i==0: r.shot("b1-"+k.replace(" ","-"))
    put_("lines")
r.undo("set %s _off false"%UW); r.undo("call %s.gameObject.SetActive true"%GR)
mk=r.mark(); out=S.film(r,"e2e-s22-lines",[(1,go,None)],state={"hands":True}); show(out.get("before"))
import statistics as st_
for k,v in res.items(): show(k,v,"median",round(st_.median(v),3))
show([l[-260:] for l in r.said(mk).splitlines() if re.search(r"Run memory|Replay cards|Replay sounds",l)],errs(mk)[:3])
