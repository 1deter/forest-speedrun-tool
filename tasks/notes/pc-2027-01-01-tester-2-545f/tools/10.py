R2=P.load_file(e2e.ROOT/"tests"/"rounds"/"02_clean_run.py","r2h")
r.site.category("zz-two","name = ZZ Two\n"+R2._NEW+"end = event crafted-bomb-timed"); P.site_categories(r,{"zz-two":""}); r.shared("run_report").sending(r); show("url local",g.get(e2e.PLUGIN,g.mod("upload")+"._url.Value"))
v=g.get(e2e.PLUGIN,g.mod("upload")+"._token.Value"); show("site token","empty" if not (v or "").strip('"') else "set")
k=r.mark(); R2.start(r,"zz-two"); g.run("wait 1"); show("running",R2.running(r),"attempt",R2.attempt(r)); r.cheats(GodMode=True,NoEnemies=True); pic("10-run"); show(errs(k))
