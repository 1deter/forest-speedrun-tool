from r2b import *; import collections
# case 4 with counts over all views; argv: watch|plain
def mates(n=4):
    r=G.run(*["get %s %s._renderers[0]._renderer.sharedMaterial.name"%(LP,V%(29,k)) for k in range(n)],errors_ok=True); return [(b.lines or [b.error])[0].split(" = ")[-1].split(" (S")[0][:60] for b in r]
def cnt(w): b=bonus(83,52); print("  %-10s"%w,"poison at",[i for i,q in enumerate(b[:-1]) if q.startswith("Poison")],dict(collections.Counter(b[:-1])),"owned",b[-1],"materials",mates())
fresh(); R_("call %s Inventory.Equip 79 false"%LP,"wait 1.5"); cnt("start"); R_(*[put_(83,k,"PoisonnedAmmo") for k in range(3)],"wait .5"); cnt("own")
if sys.argv[1]=="watch": on(); cnt("replay"); R_(tg,"wait 2"); cnt("after")
R_("call %s Stats.JustSave"%LP,"wait 1.5"); h=re.search(r"#-?\d+",R_("type SaveSlotSelectionScreen 5000 all")[0].lines[0]).group(0); R_("call %s SaveSlotSelectionScreen.OnSlotSelection Slot5"%h,"wait 4"); cnt("saved")
e2e.to_title(t); e2e.load_slot(t,5); cnt("loaded")
