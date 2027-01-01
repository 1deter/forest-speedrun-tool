SID="e2e-t2855b"
def over(tag,*lines):
    home(); g.run("select "+SID); incave(); m=r.mark(); q=g.run(*lines,"wait 3",timeout=120,errors_ok=True); f=feet(); show(tag,*f,[a.error for a in q if a.error],"replay on",x.on(r),[l for l in inplace(m) if "done in" in l][-1:],errs(m)); r.shot("7-"+tag)
over("quick-load","restart "+SID)
over("checkpoint","call %s %s.RestartFromCheckpoint 0"%(e2e.PLUGIN,g.mod("practicerun")))
