b("get static:PlayerPreferences MotionBlur","get static:TheForestQualitySettings UserSettings.MotionBlur","get static:TheForest.Utils.LocalPlayer ImageEffectOptimizer.SkipMotionBlur")
show([l[:170] for l in g.run("fields camera",errors_ok=True)[0].lines if re.search("motion|blur",l,re.I)],[l[:170] for l in g.run("inspect camera",errors_ok=True)[0].lines if re.search("motion|blur",l,re.I)],[l[:170] for l in g.run("fields static:TheForest.Utils.LocalPlayer ImageEffectOptimizer",errors_ok=True)[0].lines if re.search("motion|blur",l,re.I)])
b("type gooseController 5000 max=4","type lb_Bird 300 max=6","tp 671.9 75 402.8 0","wait 2","player")
gs=S.nearest(r,"gooseController",3000); show("geese",gs[:7])
if gs:
    a=gs[0][1]
    for dx,dz in ((25,0),(-25,0),(0,25),(0,-25),(45,0),(-45,0),(0,45),(0,-45)): 
        q=g.run("tp %.1f %.1f %.1f 0"%(a[0]+dx,a[1]+12,a[2]+dz),"wait 1.6","get player transform.position",errors_ok=True); show((dx,dz),q[-1].error or S.value(q[-1]))
