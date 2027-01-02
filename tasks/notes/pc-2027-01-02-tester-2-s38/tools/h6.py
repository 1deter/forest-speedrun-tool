# h5's replay still open: once more, the clock read by hand
t0=q["t"][0]; g.run(*S.stand(r,t0-0.8)); g.run("call %s._clock.TogglePause"%S.runner(r))
a=g.run(*c,errors_ok=True,timeout=90); print("Paused after:",G("practicerun","_clock.Paused")); g.run(*(["call %s._clock.TogglePause"%S.runner(r)] if G("practicerun","_clock.Paused")!="True" else []))
ts=[float((re.findall(r"T = (-?[\d.]+)"," ".join(z.lines)) or ["-1"])[0]) for z in a[::3]]; print("repair from",t0,"to",q["t"][-1]); show("t and meshes at 1x",[(round(t_,2),b.parts(f_)) for t_,f_ in zip(ts,fs)]); S.over(r,mk)
