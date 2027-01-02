cnt=lambda: [S.value(q) if not q.error else q.error for q in g.run("get %s CaveSweepsSkipped"%SW,"get %s _caveSweepOff"%SW,errors_ok=True)]
def save(n):
    c0=cnt(); g.run("call static:TheForest.Utils.LocalPlayer Stats.JustSave","wait 4",errors_ok=True,timeout=60); r.shot(n+"-list"); mk=r.mark(); g.run("call %s Spikes"%FT); r.real("click",0.1,1560,672); g.run("wait 7"); q=g.run("call %s Spikes"%FT,errors_ok=True)[0]
    show(n,"skipped, on:",c0,"->",cnt(),"| log:",[l.split("] ",1)[-1][:120] for l in r.said(mk).splitlines() if re.search("Load timing|Performance:|skipped|Error|Exception",l)],"| spikes",re.findall(r"(\d+(?:\.\d+)?) ms"," ".join(q.lines))[:8],"priv",priv()); r.shot(n+"-after")
r.undo("call %s _self.RemoveCaveSweep"%SW)
show(g.run("call %s _self.RemoveCaveSweep"%SW)[0].lines); save("off1"); save("off2")
show(g.run("call %s _self.ApplyCaveSweep"%SW)[0].lines); save("on1"); save("on2")
show(g.run("call %s _self.RemoveCaveSweep"%SW)[0].lines,cnt())
for n in ("off1-list","on2-list","on2-after"): cr(n+"-s",n,(0,0,1920,1080),480)
sheet("a3",["off1-list-s","on2-list-s","on2-after-s"],3)
