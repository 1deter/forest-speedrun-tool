"""spots.py: adds my terrain spots to the copy's file (kept version: keep/my-segments.t19.txt is untouched)"""
S=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\segments\my-segments.txt"; K=r"C:\ForestCopies\t30\keep\my-segments.t19.txt"
A=[("s-30a000000001","t30 last","650 95.05 -693 0 0","650 95.05 -693 3 3 3","650 95 -664 30 60 3"),
("s-29a000000001","t29 tags","650 95.05 -693 0 0","650 95.05 -693 3 3 3","650 95 -664 30 60 3"),
("s-28a000000009","t28 far","1334 46.2 -580 270 0","1334 46.2 -580 2 4 2","1272 46.2 -580 3 40 30"),
("s-28a000000008","t28 flat","650 95.05 -693 0 0","650 95.05 -693 3 3 3","650 95 -664 30 60 3"),
("s-28a000000001","t28 slope","390 95.6 -701 180 0","390 95.6 -701 3 6 3","390 104 -727 14 40 3"),
("s-28a000000002","t28 down","390 106.7 -727 0 0","390 106.7 -727 3 6 3","390 95 -703 14 40 3"),
("s-28a000000003","t28 swim","330 41 1400 0 0","330 41 1400 3 12 3","330 41 1425 30 60 3"),
("s-28a000000004","t28 rope","610.6 70 416.2 22 0","611 69.5 416.8 1.5 3 1.5","611 88 417 5 5 5"),
("s-28a000000005","t28 stairs","632 95.8 -685 180 0","632 95.8 -685 2.5 8 2.5","632 99 -704 14 40 3"),
("s-28a000000006","t28 crouch","650 95.05 -693 0 0","650 95.05 -693 3 3 3","650 95 -680 30 60 3"),
("s-28a000000007","t28 cave","1277.6 -69.9 588 30 0","1277.6 -70 588 2.5 6 2.5","1285.2 -69 601 8 14 4")]
t=open(K,encoding="utf-8").read().rstrip()+"\n"
for i,n,s,a,e in A: t+="\n[segment]\nid       = %s\nname     = %s\ncategory = Segments\nspawn    = %s\nstart    = box %s\n%send      = box %s\n"%(i,n,s,a,"check    = box 650 95 -684 30 60 1\n" if "tags" in n else "check    = box 650 95 -664 30 60 3\n" if "last" in n else "",e)
old=open(r"C:\ForestCopies\t30\keep\seg-old.txt",encoding="utf-8").read()
import re
t+="\n"+"\n".join(b.strip()+"\n" for b in re.split(r"\n(?=\[segment\])",old) if re.search("NONE",b))
open(S,"w",encoding="utf-8").write(t)
import b; b.show(b.run("call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload\nwait 1\nspots t28",30))
