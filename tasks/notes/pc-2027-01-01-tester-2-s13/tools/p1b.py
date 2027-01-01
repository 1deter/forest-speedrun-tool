t0=time.time(); x.calm(r); g.run("wait 1"); show("max before WATCH",md()); mk=r.mark()
sb.show(r,"e2e-r40-walk"); sb.view(r,"FirstPerson")
# entry time: paused step over it
g.run(*sb.stand(r,8.0)); g.run("wait 2"); sh("a-surface")
jump(28.0,4); E=[float(re.search(r"cave switch at ([\d.]+)",l).group(1)) for l in switches(mk) if "cave switch at" in l]; show("switches",switches(mk),E)
g.run(*sb.stand(r,8.0)); g.run("wait 2.5"); show("st",st())
e0=E[0] if E else 11.91
tr=jump(e0+10); show(st()); sh("a1"); time.sleep(3); sh("a2"); show("3 s apart",diff("a1","a2"),"after 1",md())
show("run inside",lum("h1b-run-inside") if (r.folder/"h1b-run-inside.png").exists() else [p_.name for p_ in r.folder.glob("*inside*")])
jump(8.0,5); sh("b-surface"); show("to the surface before",diff("a-surface","b-surface"))
show("took",round(time.time()-t0),errs(mk)[:4])
