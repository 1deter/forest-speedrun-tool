from hold import *
p=pos()
def eat(n): ty("hud speed"); sh(n+"a"); hold(ENT,.9); sh(n+"b"); st(n)
R(["wait .1"]); click(1742,191); sh("r0"); eat("r"); key(ESC); time.sleep(.3); sh("r9")
B("tool run"); shut(); time.sleep(.3); click(960,450); sh("t0"); eat("t"); key(ESC); time.sleep(.3); sh("t9")
B("edit type one"); shut(); time.sleep(.3); click(642,296); sh("c0")
said(p,r"ommand line:|Practice:|xception|ettings|rofile|HUD"); sheet("G5",c=3,w=700)
