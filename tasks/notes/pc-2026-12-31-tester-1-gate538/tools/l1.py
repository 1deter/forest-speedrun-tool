import subprocess,sys
def key(c): subprocess.run([sys.executable,"scripts/sendinput.py","key","0.15",c,"0.06"],capture_output=True,text=True)
view_from(TT); m=r.mark(); g.run("hold Take 1.0","wait 2"); pic("l1-tort"); show("tortoise after take",rd("get %s GameObject.activeInHierarchy"%AN),[l.split("] ",1)[-1][:160] for l in r.said(m).splitlines() if "Bridge" not in l][-5:])
mine={k:v for k,v in roots().items() if k not in had0 and re.search("Dummy|RAGDOLL|Arm\\(|Leg\\(|Head\\(",v)}
look(); p0={k:pos(k) for k in mine}; m=r.mark(); x.watch(r,W); s.view(r,"Free"); aim(45); pic("l1-in"); key("01"); time.sleep(1.5); show("replay on after the ESC key",x.on(r)); x.on(r) and x.leave(r); look(); pic("l1-esc")
x.watch(r,W); time.sleep(1.5); g.run("restart "+W,timeout=60); time.sleep(1.5); show("replay on after RESTART",x.on(r),"holding",f.holding(g)); look(); pic("l1-restart"); g.run("release all")
show("PLACES",*["\n  %s %s -> %s"%(mine[k][:44],p0[k],pos(k)) for k in mine]); show("LOG",*["\n  "+l for l in seen(m)],*["\n  "+l.split("] ",1)[-1][:160] for l in r.said(m).splitlines() if "Replay camera: off" in l])
