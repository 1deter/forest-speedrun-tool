from z import *
e2e.load_slot(t,5); dll(); cheat(True); print("loaded",pos())
f=str(sorted((e2e.CONFIG/"runs"/"newgame-e2e-new-game").glob("*48.403*"))[0]).replace("\\","/"); m=mark()
R("call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t67/dll/Hw5.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear")
print([ (b.lines[:2],b.error) for b in R("tab close","call static:Hw5 Watch "+f)][-1])
for _ in range(40):
    if on(): break
    time.sleep(.3)
print("on",on(),g(C+".Duration")); R("wait 1","shot w0"); shot("w0"); sheet(["w0"],"w0.jpg",1280,1); since(m,"xception|atch|Replay|loss")
