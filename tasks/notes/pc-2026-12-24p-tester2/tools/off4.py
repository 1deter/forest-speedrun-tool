from lib import *
m0=t.log.mark(); t0=time.time()
if not e2e.in_game(G) or True: e2e.to_title(t)
G.run("newrun e2e-new-game Normal",timeout=240); t.log.wait(r"Run mode: attempt \d+ started.*",m0,150,"start"); time.sleep(1.5); m=t.log.mark()
I="static:LocalPlayer"; bp='"INVENTORY/BackPackVisuals/Renderers/BackPack"'
R_=lambda *c:[print("ERR",x.cmd,x.error) for x in G.run(*c,errors_ok=True) if x.error]
R_("axis Vertical 1 2","wait 2.2","press Jump 5","wait 1.2","hold Crouch .6","wait 1","press Fire1 5","wait 1.5","press Lighter 5","wait 1.5",
 *["call %s Inventory.AddItem %s"%(I,a) for a in ("57 2 true true null","53 2 true true null","54 1 true true null")],
 "press Inventory 5","wait 2","set %s QuickSelectCombine._combiningItemId 53"%bp,"call %s QuickSelectCombine.SetItemAsQuickSlot 2"%bp,
 *["call %s Inventory._craftingCog.Add %s 1 null"%(I,i) for i in (57,53,54)],"wait .5","call %s Inventory._craftingCog.DoCraft"%I,"wait 1","press Inventory 5","wait 1.5",
 "press Esc 5","wait 5","press Esc 5","wait 1.5","shot fin0","call player PlayerStats.Hit 1000 true Physical")
print("death sent",round(time.time()-t0),flush=True)
F="static:LocalPlayer ActiveAreaInfo."
for _ in range(60):
    if "True" in str(G.run("get "+F+"_isInCaves",errors_ok=True)[0].lines): break
    time.sleep(1)
print("in the cave",round(time.time()-t0),flush=True); time.sleep(4)
R_("call "+F+"SetCurrentCave NotInCaves","wait .5","call "+F+"SetCurrentCave Cave02","wait 1","shot fin1")
try: print(t.log.wait(r"Replay runner: the run recorded.*",m,20,"finish").group(0))
except Exception as x: print(x)
time.sleep(8)
print("\n".join(l[24:330] for l in t.log.since(m).splitlines() if re.search(r"Run mode|Death|pload|Replay (keys|runner|marks|world)|xception|Game event|\[Error|ActionRec|Attempts",l)))
shots(Path("C:/ForestCopies/t67"),["fin0","fin1"]); print(round(time.time()-t0))
from PIL import Image
S=Image.new("RGB",(1920,624))
for k,n in enumerate(("fin0","fin1")): S.paste(Image.open("../%s.png"%n).convert("RGB").resize((960,624)),(k*960,0))
S.save("../fin.jpg")
