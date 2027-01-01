from pathlib import Path
m=r.mark(); t=time.time(); q=g.run("restore e2e-tap-s0 load","wait 3",timeout=100)[0]; show("Full load %.1f s"%(time.time()-t),q.error or " ".join(q.lines)[:200],d.here(r)); r.shot("17-full"); show(errs(m))
L=Path(r"C:\ForestCopies\2\BepInEx\LogOutput.log").read_text(encoding="utf-8",errors="replace").splitlines()
show("lines",len(L)); bad={}
for l in L:
    if l.startswith(("[Error","[Warning","[Fatal")) or "Exception" in l: k=re.sub(r"[\d.]+","#",l)[:190]; bad[k]=bad.get(k,0)+1
show(json.dumps(bad,indent=1))
