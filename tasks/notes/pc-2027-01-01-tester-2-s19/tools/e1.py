import shutil
rs=P.load_file(e2e.ROOT/"scripts"/"round_site.py","rs9") if "rs" not in globals() else rs
PD="C:/ForestCopies/2/BepInEx/plugins/ForestOverlay.Practice.dll"
def cfgset(v): e2e.CFG.write_text(rs.with_values(e2e.CFG.read_text(encoding="utf-8-sig"),v),encoding="utf-8")
def nots():
    o=[]; pa=g.mod("update")+".Ctx.Notice._stack."
    for i in range(int(g.get(e2e.PLUGIN,pa+"Count") or 0)):
        a=[S.value(q) for q in g.run("get %s %s_shown[%d].What"%(e2e.PLUGIN,pa,i),"get %s %s_shown[%d].Why"%(e2e.PLUGIN,pa,i),errors_ok=True)]; o.append(" / ".join(str(v).strip('"') for v in a))
    return o
def btw(): shutil.copyfile("C:/ForestCopies/3/BepInEx/plugins/ForestOverlay.Practice.dll",PD); cfgset({("General","FreshSlate"):"0"})
r.restart_game(btw); u=time.time()
for k in range(9):
    a=nots(); show("%.1f"%(time.time()-u),a)
    if k in (0,1,3): r.shot("e1-%d"%k); show("pic",k)
    if k>1 and not a: break
    g.run("wait 1.5")
show([l.split("] ",1)[-1][:170] for l in (e2e.ROOT,) and open("C:/ForestCopies/2/BepInEx/LogOutput.log",encoding="utf-8",errors="replace").read().splitlines() if "Fresh slate" in l or "ForestOverlay.Practice" in l][:6])
