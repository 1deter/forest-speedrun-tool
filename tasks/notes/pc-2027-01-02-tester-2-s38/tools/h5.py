# ... its replay still open: played at 1x over the repair, the meshes counted as it runs
t0=q["t"][0]; g.run(*S.stand(r,t0-0.8)); g.run("call %s._clock.TogglePause"%S.runner(r)); fs=[r.folder/("live1x-%02d.txt"%i) for i in range(34)]
c=[]
for f_ in fs: c+=[S.elapsed(r) if False else "get %sT"%C,P_("Drawn",H["at"][0],H["at"][1],9,f_),"wait 0.05"]
a=g.run(*c,errors_ok=True,timeout=90); g.run("call %s._clock.TogglePause"%S.runner(r))
ts=[S.number(z) for z in a[::3]]; print("repair from",t0,"to",q["t"][-1]); show("t and meshes at 1x",[(round(t_,2),b.parts(f_)) for t_,f_ in zip(ts,fs)]); S.over(r,mk)
