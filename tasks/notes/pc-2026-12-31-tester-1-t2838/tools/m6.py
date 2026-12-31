def tree(h,d=0):
    L=g.run("inspect %s"%h,errors_ok=True)[0].lines; txt=" ".join(L); show("  "*d+(L[0] if L else "?"),"PS" if "ParticleSystem" in txt.split("children")[0] else "")
    if "UnityEngine.ParticleSystem" in txt.split("children")[0]: 
        for k in ("main.simulationSpace","startLifetime"): show("  "*d+"  ",k,g.run("get %s ParticleSystem.%s"%(h,k),errors_ok=True)[0].lines)
    if d<4 and "children (" in txt:
        for m in re.findall(r"#-?\d+",txt.split("children (")[1])[:8]: tree(m,d+1)
tree("#23340")
b("call static:TheForest.Items.ItemDatabase ItemById 71"); h=re.search(r"#-?\d+"," ".join(g.run("call static:TheForest.Items.ItemDatabase ItemById 71",errors_ok=True)[0].lines))
for f in ("_throwerProjectilePrefab","_projectilePrefab","_worldPrefab","_heldPrefab"):
    a=g.run("get static:TheForest.Items.ItemDatabase _instance._itemsCache[71].%s"%f,errors_ok=True)[0]; show(f,a.error or a.lines)
b("get static:TheForest.Utils.LocalPlayer Inventory.RightHand._itemId","get #-47218 LightableItemController.isLit","fields static:TheForest.Utils.LocalPlayer Inventory.RightHand")
for w in ("Molotov","mutantFireBomb"):
    a=g.run("call static:UnityEngine.Resources FindObjectsOfTypeAll UnityEngine.GameObject",errors_ok=True)[0]; show(a.error or len(a.lines)); break
