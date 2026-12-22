"""behind.py: the start pose of flat, slope, crouch, cave with Behind = HIDDEN, FAINT, SEE-THROUGH, and hidden with the old height (LineDrop 0)"""
import b
from PIL import Image
L=[];N=[]; F="set BepInEx_Manager OverlayPlugin._host._modules[practicerun]._lines.LineDrop "
for s in "817":
    L+=["select s-28a00000000"+s,"restart s-28a00000000"+s,"waitidle 20","wait 1.6"]
    for k in ("OLD","HIDDEN","FAINT","SEE-THROUGH"):
        n="bh%s%s"%(s,k[0]); N.append(n); L+=["setting views.lines.behind "+("HIDDEN" if k=="OLD" else k),F+("0" if k=="OLD" else "2.23"),"wait 0.4","shot "+n,"wait 0.3"]
L+=["setting views.lines.behind HIDDEN"]
for c,r in b.run("\n".join(L),70):
    if "rror" in " ".join(r): print(c," ".join(r)[:300])
B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"; W,H=960,480; o=Image.new("RGB",(W*2,H*6))
for i,n in enumerate(N):
    m=Image.open(B+"\\"+n+".png").convert("RGB").crop((480,540,1440,1020)); o.paste(m,(i%2*W,i//2*H))
o.save("../out/behind.jpg",quality=85)
