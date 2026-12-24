"""k4.py <id> <tag> <t,t,..>: paused jumps; near crow's pose and a crop of each"""
import sys; WID,TAG,TS,CN=(sys.argv[1],sys.argv[2],[float(v) for v in sys.argv[3].split(",")],(sys.argv+["crow"])[4]) if __name__=="__main__" else ("","",[],""); sys.argv=["x"]
from k1 import *
from PIL import Image,ImageDraw
def dll9(): dll8(); R_("call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t64/probe9/out/Fp9.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null")
def near9(n,rad=5,name="crow"): v=said(R_("call static:Fp9 To %s/%s.txt %s %s"%(BD,n,name,rad))[0]); return open(BD+"/%s.txt"%n).read() if v[:2]=="ok" else v
def crops(n,out,c=4,box=(400,560,1500,1080)):
    shots(Path(BD),n); w,h=550,260; o=Image.new("RGB",(c*w,-(-len(n)//c)*h))
    for i,k in enumerate(n): im=Image.open(BD+"/%s.png"%k).convert("RGB").crop(box).resize((w,h)); ImageDraw.Draw(im).text((5,5),k,fill="red"); o.paste(im,(i%c*w,i//c*h))
    o.save("C:/ForestCopies/t64/b/"+out,quality=82)
if __name__=="__main__":
    dll9(); L=Tail()
    if not on_():
        R_("tab close","select "+WID,"restart "+WID,"wait 1","call %s %s._timer.SelectComparison Best"%(P,M),"set static:Cheats GodMode true","tp 640 95.1 -660 0","wait .8",timeout=60); watch()
    n=[]
    for i,T in enumerate(TS):
        R_(*to(T,"true"),"wait .5","shot j%s_%d"%(TAG,i)); n.append("j%s_%d"%(TAG,i)); print("T",T,near9("j%s_%d"%(TAG,i),5,CN)[:1100])
    crops(n,"j%s.jpg"%TAG); logs_(L)
