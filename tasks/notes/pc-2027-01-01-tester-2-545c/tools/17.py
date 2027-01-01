S_=r.shared("side_by_side"); RH=lambda: g.get(LP,"Inventory.RightHand._itemId")
show("owns axe",S_.many(r,80)); b("call %s Inventory.AddItem 80 1 true false"%LP if False else S_.add(80)); g.run("wait 1"); show("owns",S_.many(r,80),"hand",RH())
b(S_.equip(80)); g.run("wait 3"); show("hand",RH()); pic("17-axe")
if RH()!="80":
    for sl in ("Slot1","Slot2","Slot3","Slot4"): g.run("press "+sl,"wait 2",errors_ok=True); show(sl,RH())
k=r.mark(); g.run(LN,"wait 0.5"); r.real("hover",0,60,60); g.run("wait 0.3"); show("before",cur(),OPEN(),"God",g.get("static:Cheats","GodMode"))
n=int(g.get(DH,"Deaths")); g.run("call player PlayerStats.Hit 500 true Physical","wait 3"); r.until("in the game again",lambda: e2e.in_game(g),60); g.run("wait 1")
for i in range(5): show("hand",RH(),"swing",g.run("anim player",errors_ok=True)[0].lines[:3] if i==0 else ""); r.shot("17-s%d"%i); g.run("wait 0.2")
show("deaths",int(g.get(DH,"Deaths"))-n,"pointer",cur(),"line",OPEN(),errs(k)); L.close(r)
