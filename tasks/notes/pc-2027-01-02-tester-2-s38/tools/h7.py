# the floating cabin's repair at 1x, with the clock (h4 to h6 asked for it by a name the helpers use)
r.step="s38h7"; mk=S.show(r,"e2e-s38-boat2"); q=out["through"]["boat-repair"]; t0=q["t"][0]; CK=S.runner(r)+"._clock."
g.run(*S.stand(r,t0-0.5)); fs=[r.folder/("live1y-%02d.txt"%i) for i in range(50)]; c=["call %sTogglePause"%CK]
for f_ in fs: c+=["get %sT"%CK,P_("Drawn",H["at"][0],H["at"][1],9,f_),"wait 0.02"]
a=g.run(*c,errors_ok=True,timeout=90)[1:]; g.run("call %sTogglePause"%CK)
ts=[float((re.findall(r"T = (-?[\d.]+)"," ".join(z.lines)) or ["-1"])[0]) for z in a[::3]]; v=[(round(t_,2),b.parts(f_)) for t_,f_ in zip(ts,fs)]
show("repair in the run from",t0,"at 1x from",v[0],"to",v[-1],"counts",sorted({n for _,n in v}),"longest gap",round(max(y-x_ for x_,y in zip(ts,ts[1:])),3)); S.over(r,mk)
