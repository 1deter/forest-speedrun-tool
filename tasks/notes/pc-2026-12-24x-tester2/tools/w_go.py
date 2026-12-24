from ob import *
"""w_go.py <run file part>: slot 5 loaded, the official run watched"""
M="OverlayPlugin._host._modules[practicerun]"; C=M+"._clock"; on=lambda:G.get(P,M+"._camOn")=="True"
m=t.log.mark(); f=str(sorted((e2e.CONFIG/"runs"/"newgame-e2e-new-game").glob("*%s*"%ARG[0]))[-1]).replace("\\","/")
if not e2e.in_game(G):
    U=G.run("call static:TheForest.Utils.SaveSlotUtils GetUserPath",errors_ok=True)[0].lines; print(U)
    e2e.load_slot(t,5)
R("set static:Cheats GodMode true","set static:Cheats NoEnemies true","call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t70/dll/Hw5.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear")
b=R("tab close","call static:Hw5 Watch "+f)[-1]; print(b.lines[:2],b.error)
for _ in range(60):
    if on(): break
    time.sleep(.3)
print("on",on(),G.get(P,C+".Duration")); R("wait 1","shot w0"); sheet(["w0"],1)
print("\n".join(l[25:260] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("Replay|xception|not found|capture",l))[-2500:])
