from PIL import Image,ImageChops
from pathlib import Path
D=Path("C:/ForestCopies/t58")
for p in sorted(D.glob("old_*.png"),key=lambda q:q.stat().st_mtime):
    q=D/p.name.replace("old_","new_"); d=ImageChops.difference(Image.open(p).convert("RGB"),Image.open(q).convert("RGB")).convert("L").point(lambda v:255 if v>24 else 0)
    if d.getbbox(): print(p.name,d.getbbox(),d.histogram()[255])
    else: print(p.name,"same",end="; ")
