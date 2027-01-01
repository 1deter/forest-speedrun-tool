r.shot("9-now"); show(d.here(r)); show(rel(r.mark()) if 0 else "")
from pathlib import Path
L=Path(r"C:\ForestCopies\2\BepInEx\LogOutput.log").read_text(encoding="utf-8",errors="replace").splitlines()
show(*[l[:170]+"\n" for l in L if l.strip() and "Bridge #" not in l and "Perf" not in l][-14:])
o=refind(); show(o)
