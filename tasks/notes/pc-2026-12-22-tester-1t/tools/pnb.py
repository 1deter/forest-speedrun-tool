"""pnb.py: zzpan (saved start by the CIE_LowerRoom panels): a real bomb at the feet as control, counts of panels before / after / after a restart"""
from pan1 import *
D=os.path.dirname(q.DIR)
R(["set static:Cheats GodMode true","tp -1297.13 -180.76 1225.08 122","wait 1.5","call %s Inventory.AddItem 29 5 true false null"%LP,"call %s Inventory.Equip 29 false"%LP,"wait 1.8"])
i=mk.mk("zzpan",[],None); shutil.copy(D+r"\savestates\segments\%s.fosave"%i,D+r"\savestates\segments\zzpan.fosave")
open(D+r"\segments\zz-pan.txt","w").write("[segment]\nid       = zzpan\nname     = zz panels\ncategory = zz\nspawn    = -1297.13 -180.76 1225.08 122.00 0.00\nstart    = event first-input\nend      = zone 428.00 78.48 -4.00 4.00\nsplit    = Finish\n")
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","select zzpan","restart zzpan","wait 2.5"]); p=os.path.getsize(q.LOG)
print("at",P(),"panels",panels()[0]); S("pb0",w=640,wait=.05); key("11",.05); fire(); time.sleep(.6); print("bomb",re.findall(r"^#.*m$",R(["type Bomb 40"]),re.M)); time.sleep(3.2); print("after the blast",panels()[0],P()); S("pb1",w=640,wait=.05)
R(["tp 428 78.48 -4","wait 2"]); print("\n".join(x[:200] for x in log(p,"Replay (props|sounds|actors): the run|finished|xception"))); R(["restart zzpan","wait 2.5"]); print("restart",panels()[0])
