"""bx4.py: zzu, uphill: throw, watch 5 s, back off to the end, WATCH in first person with grabs of both"""
import sys; sys.argv=["bx4","x4"]
from bw import *
if G(PR+"._camOn")=="True": S("x3e",w=640); key(ESC); time.sleep(1.5); S("x3esc",w=640)
p=os.path.getsize(q.LOG)
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","set static:Cheats GodMode true","call %s Inventory.AddItem 29 5 true false null"%LP,"select zzu","restart zzu","wait 1.5","call %s Inventory.Equip 29 false"%LP,"wait 2"])
S("x4a",w=640); front(); g=Grab(); key("11",.1); t0=time.time(); fire(); time.sleep(6); g.end("x4run",t0); dn("1F"); time.sleep(3.6); up("1F"); print(P()); S("x4b",w=640)
p2=won("zzu"); g=Grab(); time.sleep(1); v,t=clk(); time.sleep(6); g.end("x4rep",t-v)
print("\n".join(x[:220] for x in log(p,"Replay props|finished|xception")))
