# step 3 of T-2892: 40 s of a replay that plays, its view from a little above the runner: new roots, and pictures
S.show(r,S1); S.view(r,"ThirdPerson"); g.run(*S.stand(r,0.1)); RT=lambda:{}
pics=[]; seen={}; t1=time.time()
g.run("call %s._clock.TogglePause"%RC)
for i in range(8):
    for w_ in ("Feather_High","Blood","Splash"):
        for l in g.run("find %s"%w_,errors_ok=True)[0].lines:
            if "[inactive]" not in l and "#-" in l: seen.setdefault(re.search(r"#-\d+",l).group(0),(w_,i,l.strip()[:90]))
    n="g%d"%i; r.shot(n); pics.append(n); g.run("wait 1")
    S.hold(r); g.run(*S.stand(r,0.1+i*.8)); g.run("call %s._clock.TogglePause"%RC)
show("looked",round(time.time()-t1,1),"s",[v for v in seen.values()][:14]); x.leave(r); crop(pics,"g",(0,0,1,1))
