mk13=r.mark(); z=time.time(); C.start(r); at2=C.mode(r,"_attemptId"); g.run("wait 3","call %s Spikes"%FT); show("next attempt",at2,C.attempt(r),"running",C.running(r),T_(),round(time.time()-z))
C.craft(r,C.BOMB); r.until("the run's end",lambda: g.get(e2e.PLUGIN,g.mod("runresults")+"._resultsOpen")=="True",20); show("finished",round(time.time()-z))
for a_ in (at1,at2):
    sh.on_site(r,a_); c_,tx=r.site.http("GET","/api/attempts/%s/log"%a_,admin=True); pl=[l for l in tx.splitlines() if "perf" in l[:12]]; show(a_,c_,len(tx),"perf lines",len(pl)); (r.folder/(a_+".perf.txt")).write_text("\n".join(pl) or tx[:3000],encoding="utf-8"); show([l[:110] for l in pl if re.search(r"perf(\||.load|.gc|.area)",l)][:12] or tx[:200])
show([l.split("] ",1)[-1][:150] for l in r.said(mk13).splitlines() if re.search(r"(Load timing: hitch|Perf \(|Spikes: )",l) and "Bridge" not in l][:12],errs(mk13)[:2])
