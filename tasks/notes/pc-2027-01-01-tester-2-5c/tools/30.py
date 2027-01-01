# T-1588 14 again: the largest run made today, with buildings in it
import pathlib
F=r.shared("replays").files(r); c=[pathlib.Path(str(q)) for s_ in ("e2e-5c-dock","e2e-5c-rides2","e2e-5b-spikes2","e2e-5c-title") for q in F.runs(s_)]
c=sorted([q for q in c if q.exists()],key=lambda q:-q.stat().st_size); show([(q.parent.name[:30],q.stat().st_size) for q in c[:6]])
to=r.folder/"sizes2.txt"; show(g.run("call static:ForestOverlay.Game.BuildProbe Sizes %s %s"%(str(c[0]).replace("\\","/"),str(to).replace("\\","/")),errors_ok=True)[0].lines[:3]); show(to.read_text(encoding="utf-8-sig")[:1800])
