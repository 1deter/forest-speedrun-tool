from pathlib import Path
L=Path(r"C:\ForestCopies\2\BepInEx\LogOutput.log").read_text(encoding="utf-8",errors="replace").splitlines()
i=[k for k,l in enumerate(L) if "in place: starting" in l][3]; 
for l in L[i:i+60]:
    if l.strip() and "Bridge #" not in l: show(l[24:1100])
g.run("tp 981.5 64.5 -593.7 270","wait 2"); show(d.here(r)); 
