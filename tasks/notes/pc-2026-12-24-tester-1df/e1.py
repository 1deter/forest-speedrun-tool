from hold import *
p=pos()
print("esc-type HUD speed:",G(M%"commandline"+".PanelOpen"))
click(1685,221); sh("e1"); st("box")
# 2: ESC held with a line typed
ty("hud speed","e2"); st("typed"); hold(ESC,2); sh("e3"); st("esc held 2 s"); print("text",repr(rows()[-60:]))
hold(ESC,2); sh("e4"); st("esc held again")
# 1: ENTER held
ty("hud speed"); hold(ENT,2); sh("e5"); st("enter held 2 s")
key(ENT); time.sleep(.5); sh("e6"); st("enter again")
said(p,r"ommand line|Practice:|xception|HUD"); sheet("E1",c=2,w=800)
