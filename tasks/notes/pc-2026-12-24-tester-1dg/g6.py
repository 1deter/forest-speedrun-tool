from hold import *
p=pos()
click(1648,220); sh("c1"); st("clear box"); ty("hud speed"); hold(ENT,1.5); sh("c2"); st("enter held"); key(ESC); time.sleep(.3); sh("c3"); st("esc")
R(["tab close","wait .5"]); hs="get %s Inventory.RightHand"%LP
def pl(l): print("%-26s line %s paused %s menu %s anim %s"%(l,G(CLM+".PanelOpen"),G("static:TheForest.Utils.LocalPlayer FpCharacter.Locked"),OPEN(),G(LP+" Inventory.CurrentView")))
R(["call %s Inventory.Equip 80 false"%LP,"wait 1.5"]); pl("play"); sh("p0")
ty("hud speed","p1"); key(ENT); time.sleep(.5); sh("p2"); pl("enter ran")
ty("hud"); key(ESC); key(ESC); time.sleep(.4); sh("p3"); pl("esc closed")
ty("hud"); pl("open"); click(300,900); time.sleep(.12); sh("p4",0); time.sleep(.25); sh("p5",0); pl("click beside")
said(p,r"ommand line:|Practice:|xception|swing|cleared|ause"); sheet("G6",c=3,w=700)
