# a recording (RECORD) with a pause in it
t0=time.time(); x.calm(r); run=g.mod("practicerun"); d=e2e.CONFIG; before={p for p in d.rglob("*") if p.is_file()}; mk=r.mark()
g.run("call %s %s.ToggleRecording"%(e2e.PLUGIN,run),"wait 0.5","axis Vertical 1 1","wait 1.2"); K("01",3.0); K("01",1.0); g.run("wait 0.5","call %s %s.ToggleRecording"%(e2e.PLUGIN,run),"wait 2")
show([l[22:260] for l in r.said(mk).splitlines() if "ecord" in l][:6]); new=[p for p in d.rglob("*") if p.is_file() and p not in before]; show([str(p)[-90:] for p in new],errs(mk)[:4],round(time.time()-t0))
