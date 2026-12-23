from R import *
S="s-28a000000008"; tag="gate"; A1="get %s WallDefensiveGate._target1.localEulerAngles"
def gs(): return re.findall(r"(#-?\d+)\s+Ex_WallDef",val(q(["type WallDefensiveGate 90 max=4"])))
def built(): return re.findall(r"(#-?\d+)\s+Ex_WallDef",val(q(["find Ex_WallDefensiveGateBuilt(Clone) max=5"])))
say(["call static:TheForest.Utils.LocalPlayer Inventory.StashLeftHand","call static:TheForest.Utils.LocalPlayer Inventory.StashEquipedWeapon false"])
g=gs()[0]; r=Script(tag,S); a=A1%g
r.do("tp 652.5 95.3 -677.5 270 0","wait .6",a); r.shot("open",.2); r.do("press Take 4","wait .35",a); r.shot("shutting",.0); r.do("wait .8",a); r.shot("shut",.1); r.do("press Take 4","wait .35",a); r.shot("opening",0); r.do("wait .9",a); r.shot("open again",.1)
r.do("tp 655 95.6 -690 270 0","wait .5","~Bu Make WallDefensiveGate","wait .8","~Bu Points 650,92.7,-692.5/650,92.7,-687.5","wait .3","~Bu Place","wait .8","~Bu Build","wait .3"); r.shot("new gate, just built",0); r.do("wait 1.5","tp 648.5 95.3 -687 270 0","wait .5"); r.shot("new gate up close",.1); r.do("press Take 4"); r.do("wait 1.2"); r.shot("new gate used",.1); r.do("press Take 4","wait 1.2"); r.shot("new gate back",.1)
r.go(w=130); print(gs())
