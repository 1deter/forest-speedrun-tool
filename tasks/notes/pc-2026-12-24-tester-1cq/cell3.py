from cell import *
D="C:/Users/user/AppData/Local/Temp/claude/s/499020143632/scratchpad/mp/m3/out/Mp3.dll"
R(["call static:System.Reflection.Assembly LoadFrom "+D,"set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear"])
print(re.findall(r"(?:returned|error).*",R(["call static:Mp3 Wipe _visitedAreas","wait 1.6"])),cnt())
key("32"); time.sleep(1.6); S("cm_a",None,800,.05)
for p in ("837.0 16 886.0","611.27 67.92 938.24"):
    fade(p,["tp "+p]); print(P()); S("cm_"+p[:3],None,800,.05)
key("32")
