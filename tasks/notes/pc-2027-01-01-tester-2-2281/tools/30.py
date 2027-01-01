GR="static:TheForest.Utils.Scene HudGui.Grid"
b("get %s.gameObject.activeSelf"%GR,"get %s.transform.childCount"%GR)
n=S.number(g.run("get %s.transform.childCount"%GR)[0]) or 0
for i in range(int(n)):
    b("get %s.transform.GetChild(%d).gameObject.activeSelf"%(GR,i)) if i<3 else None
b("find ForestOverlay_Alloc","get static:ForestOverlay.Game.AllocationTracker Counting","get static:ForestOverlay.Game.AllocationTracker Exact")
pic("lines0")
