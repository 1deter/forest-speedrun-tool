# step 3 of T-2892: a replay that plays, seen from behind and above the runner, put back to its start before it ends
S.show(r,S1); S.view(r,"ThirdPerson"); g.run(*S.stand(r,0.1)); pics=[]; seen={}; t1=time.time(); g.run("call %s._clock.TogglePause"%RC)
for i in range(10):
    g.run("set %s._clock.T 0.3"%RC,"wait 1.2"); n="g%d"%i; r.shot(n); pics.append(n)
    for w_ in ("Feather_High","Blood","Splash"):
        for l in g.run("find %s"%w_,errors_ok=True)[0].lines:
            if "[inactive]" not in l and "#-" in l: seen.setdefault(re.search(r"#-\d+",l).group(0),(w_,i,l.strip()[:90]))
    g.run("wait 0.8")
show("looked",round(time.time()-t1,1),"s, clock",S.value(g.run("get %s._clock.T"%RC)[0]),[v for v in seen.values()][:14]); x.leave(r); crop(pics[::2][:4],"g",(0,0,1,1))
