import shutil,pathlib
q=pathlib.Path("C:/ForestCopies/s22-armsy-run"); q.mkdir(exist_ok=True)
for sid in ("e2e-s22-armsy","e2e-s22-k2armsy"): p_=x.files(r).runs(sid)[-1]; shutil.copy2(str(p_),str(q/(sid+"-"+pathlib.Path(str(p_)).name))); show(sid,pathlib.Path(str(p_)).name)
g.run("set static:UnityEngine.Time timeScale 1","set static:Cheats GodMode true"); show([l[:160] for l in r.log.since(0).splitlines() if "[Error" in l and "Overlay" in l][:5])
