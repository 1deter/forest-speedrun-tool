SID="e2e-1179-camp2"
def allof(): return [(n[:22],v["fsm"][:12],v["base"][:24],v["pos"][:28],v["sleepBOOL"]) for h,n,p in sorted(enemies(70),key=lambda e:e[1]) for v in [read(h)]]
mk=r.mark(); g.run("tp 1139.2 97 -660 180","wait 1","restart "+SID,timeout=300); r.until("the world's stop",lambda: f.where(g)[3]==0,15); g.run("wait 0.4")
g.run(*S.tilt(8)); a=allof(); pic("t3-wait0"); time.sleep(15); q=allof(); pic("t3-wait15"); show("the same over 15 s",a==q,len(a),len(q),"holding",f.holding(g)); [show(z) for z in a]
show([l[-170:] for l in r.said(mk).splitlines() if re.search("waits with you|asleep|laid down|placed",l)][:6])
r.real("key",0,"11",0.5); s_=f.where(g)[3]; pic("t3-run"); show("after W: scale",s_,"clock",S.value(g.run(S.elapsed(r))[0])); g.run("wait 4"); pic("t3-run4"); [show(z) for z in allof()]; show(errs(mk)[:4])
