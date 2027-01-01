t0=time.time(); sid="e2e-s9-site"; y=x.calm(r); r.shared("run_report").sending(r); R2=r.shared("02_clean_run"); show("site",r.site.url)
def act(r,out):
    g.run(S.add(S.MEAT,1),"call static:TheForest.Utils.LocalPlayer Inventory.ToggleInventory","wait 1.2"); q=g.run("type InventoryItemView 9000 max=400")[0].lines
    for w_ in ("Soda_Inv","GenericMeat_inv1"):
        h=next(re.match(r"\s*(#-?\d+)",l).group(1) for l in q if w_ in l and "SmallG" not in l); g.run("call %s InventoryItemView.UseEdible"%h,"wait 0.5",errors_ok=True)
    try: R2.craft(r,R2.CRAFTED_AXE,room=True)
    except Exception as e: show("craft",str(e)[:200])
    g.run("call static:TheForest.Utils.LocalPlayer Inventory.ToggleInventory","wait 0.8")
def walls(r,out): out["b"]=[up("Wall",F.X+4,F.Z+12),up("LogCabin",F.X+14,F.Z+24,back=14,reach=12)]
mk=r.mark()
out=S.film(r,sid,[(1.2,act,None),(0,walls,"built")],state={"hands":True}); show(out.get("b"))
g.run("wait 6"); show([l[22:220] for l in r.said(mk).splitlines() if "Upload" in l][:8]); show("errs",errs(mk)[:5],round(time.time()-t0))
