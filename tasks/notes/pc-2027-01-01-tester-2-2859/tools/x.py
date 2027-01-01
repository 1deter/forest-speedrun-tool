import glob
t=r.said(mk0) if "mk0" in dir() else open("C:/ForestCopies/2/BepInEx/LogOutput.log",encoding="utf-8",errors="replace").read()
for l in re.findall(r"families: setup run.*",t)[-1:]: show(l[:850])
p=e2e.CONFIG/"savestates"/"segments"/(SID+".fosave"); d=p.read_bytes(); import gzip
d=gzip.decompress(d) if d[:2]==b"\x1f\x8b" else d; u=d.decode("utf-8","replace"); i=u.find("sleepers"); show(u[i:i+260])
rd("now",140)
