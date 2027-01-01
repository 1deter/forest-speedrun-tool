# what is there: hands, settings, the camcorder's item, the lock's picture
show(g.run("get static:UnityEngine.Camera main.fieldOfView","get %s Fov"%"static:TheForest.Utils.PlayerPreferences",errors_ok=True)[0].lines)
for i in (68,69,101,114,118,119,173,177,179,180,181,204,206,207,208,209,210,211,212,213,257,258,259,260,261,262,263,264,265,266,267,268,269,270,271,272,273,274,275,276,277,278,279,280,281,283,284,285,286,287,288,289,290,291,292,293,294,295,296,297,298,299,300,301,302,303):
    b_=g.run("call %s.Ctx.Inventory.NameForId %d"%(S.runner(r),i),errors_ok=True)[0]; n=" ".join(b_.lines)
    if re.search(r"cam|cord|tape|snack|soda",n,re.I): show(i,n[:80])
show(r.shot("first"))
