import sys; from PIL import Image
from pathlib import Path
out,cols,*names=sys.argv[1:]; c=int(cols); D=Path("tests/e2e/reports")
def f(n): return max(D.rglob(n+".png"),key=lambda q:q.stat().st_mtime)
ims=[Image.open(f(n)).convert("RGB").resize((800,450)) for n in names]; S=Image.new("RGB",(800*c,450*((len(ims)+c-1)//c)))
for i,m in enumerate(ims): S.paste(m,(i%c*800,i//c*450))
S.save("C:/ForestCopies/t128/out/"+out,quality=82)
