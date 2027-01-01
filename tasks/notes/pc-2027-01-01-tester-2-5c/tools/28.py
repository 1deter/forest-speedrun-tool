# T-1588 14: what the largest run file here is made of
import pathlib
c=sorted([q for q in e2e.CONFIG.rglob("*") if q.is_file() and "run" in str(q.relative_to(e2e.CONFIG)).lower() and q.suffix.lower() not in (".png",".jpg",".log",".json",".cfg")],key=lambda q:-q.stat().st_size); show([(q.parent.name[:30],q.suffix,q.stat().st_size) for q in c[:6]])
to=r.folder/"sizes.txt"; show(g.run("call static:ForestOverlay.Game.BuildProbe Sizes %s %s"%(str(c[0]).replace("\\","/"),str(to).replace("\\","/")),errors_ok=True)[0].lines[:3]); show(to.read_text(encoding="utf-8")[:2500] if to.exists() else "no table")
