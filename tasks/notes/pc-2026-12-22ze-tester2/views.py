"""views.py <label> <spots,..>: at each terrain spot: the start pose, then a straight walk beside the wavy best run, two shots on the way; a sheet per label"""
import b,sys,subprocess
lab,S=sys.argv[1:3]; N=[]
for s in S.split(","):
    sp="s-28a00000000"+s; L=["set static:Cheats GodMode true","select "+sp,"restart "+sp,"waitidle 20","wait 1.6","shot %s%sa"%(lab,s),"wait 0.3"]
    if s=="6": L+=["hold Crouch 5","wait 0.6"]
    if s=="4": L+=["press Take 4","wait 1.6"]
    L+=["axis Vertical 1 %s"%("0.9" if s in "67" else "1.7"),"wait 0.75","shot %s%sb"%(lab,s),"wait 0.6","shot %s%sc"%(lab,s),"wait 0.3","release all","wait 0.3","restart "+sp,"waitidle 20"]
    for c,r in b.run("\n".join(L),60):
        if "rror" in " ".join(r): print(c," ".join(r)[:200])
    N+=["%s%s%s"%(lab,s,k) for k in "abc"]
from PIL import Image
B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"; o=Image.new("RGB",(640*3,360*(len(N)//3)))
for i,n in enumerate(N): o.paste(Image.open(B+"\\"+n+".png").convert("RGB").resize((640,360)),(i%3*640,i//3*360))
o.save("../out/v_%s_%s.jpg"%(lab,S.replace(",","")),quality=82)
