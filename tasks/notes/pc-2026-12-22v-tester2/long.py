"""long.py: item 4, two runs of 't19 long' by teleports, then TIMES at 1024x768"""
import b
S="s-19a000000001"; L=["uploads off"]
for w in (0.5,0.7):
    L+=["restart "+S,"wait 1.5"]
    for z in (-688,-683,-673,-663,-645): L+=["tp 650 95.3 %d 0"%z,"wait %.1f"%w]
    L+=["wait 1"]
L+=["get BepInEx_Manager OverlayPlugin._host._modules[practicerun]._timer.Status","shot l0","wait .3","call static:UnityEngine.Screen SetResolution 1024 768 false","wait 1.5","tab Practice","select "+S,"wait 1.5","shot l1","wait .3","call static:UnityEngine.Screen SetResolution 1366 768 false","wait 1.5","shot l2","wait .3","call static:UnityEngine.Screen SetResolution 1920 1080 false","wait 1.5","shot l3","wait .3","tab close"]
for c,r in b.run("\n".join(L),90):
    t=" / ".join(r)
    if c.startswith("get") or "rror" in t: print(c[:50],t[:200])
