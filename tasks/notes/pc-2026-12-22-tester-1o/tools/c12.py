exec(open("rs2.py").read().split("for a in sys.argv")[0])
import shutil,glob
D=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\runs\zzt119w"
CFG="BepInEx_Manager OverlayPlugin._host._modules[practicerun]._replayActorsCfg.Value"
m=sys.argv[1]
if m=="1": print(R(["set %s false"%CFG])[-60:].strip())
if m=="2":
    R(["set %s true"%CFG]); f=glob.glob(D+r"\*11.926.run")[0]
    for g in glob.glob(D+r"\*.run"): os.remove(g)
    src=open(r"..\keep\new\20261222_101519_11.926.run","rb").read().splitlines(True); k=[l for l in src if not (l.split(b"|")[0]==b"w" or l[:1]==b"x")]; open(f,"wb").writelines(k); print(len(src),"->",len(k)); R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","tab close","wait 1"])
for _ in range(2): rep(.3)
if m=="1": R(["set %s true"%CFG])
