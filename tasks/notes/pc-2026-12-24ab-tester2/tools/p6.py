"""p6.py stairs|wall|ten : a spot run in a fresh game, that kind the first thing put up"""
import sys; KIND=sys.argv[1]; sys.argv[1:]=["b"]
from b27 import *
import ob
G.run("call static:TheForest.Utils.SaveSlotUtils GetUserPath")
with Session("p6",["Stairs","WallEx"]) as S:
    m0=0; T=S.T; T.spread(); T.spot(); R=Rec(S,None); m=t.log.mark(); R.begin()
    w=lambda:G.get("static:ForestOverlay.Game.BuildWatch","_worst")
    print("before",w())
    if KIND=="stairs": ob.put("Stairs",625,-676,4,8,True,9); print("stairs",w()); ob.put("WallEx",650,-700,42,8,None); print("wall after",w())
    elif KIND=="wall": ob.put("WallEx",650,-700,42,8,None); print("wall",w()); ob.put("Stairs",625,-676,4,8,True,9); print("stairs after",w())
    else: ob.put("WallEx",650,-700,72,8,None); G.run("shot p6t"); print("ten",w())
    G.run("shot p6"); R.finish(); print("end",w())
    print("\n".join(l[25:230] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("Replay building|xception|finished|WallChunk",l))[-3500:])
import shutil; shots(Path("C:/ForestCopies/t80/shots"),["p6"])
from PIL import Image; Image.open("C:/ForestCopies/t80/shots/p6.png").convert("RGB").resize((960,540)).save("C:/ForestCopies/t80/shots/p6_%s.jpg"%KIND)
print("ALL",[l[25:200] for l in open(r"C:\ForestCopies\2\BepInEx\LogOutput.log",encoding="utf-8",errors="replace") if "ready to read" in l or "getting ready" in l])
