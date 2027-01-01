f=r.folder/"kinds.txt"; g.run("call static:ForestOverlay.Game.BuildProbe Kinds "+str(f).replace("\\","/"),errors_ok=True)
t=f.read_text(errors="replace").splitlines() if f.exists() else []; show(len(t),[l[:90] for l in t if "abin" in l])
