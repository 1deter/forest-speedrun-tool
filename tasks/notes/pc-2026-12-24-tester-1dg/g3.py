from hold import *
DEL=(1193,566)
def box(name):
    if G(CLM+".PanelOpen")=="True": R([CL+".Toggle","wait .1"])
    B("edit "+name); shut(); R(["wait .3"]); click(1685,221); time.sleep(.2)
def btn(on,b="left"):
    d,u=(2,4); I.mouse(0,0,0,d if on else u)
def asked(): return G(PR+"._ask") if 0 else ""
p=pos()
box("Type one"); sh("g1"); st("box")
ty("hud speed","g2"); click(*DEL); sh("g3"); st("3 click Delete beside bar")
ty("hud speed"); click(588,288); sh("g4"); st("3 click on row")
if G(CLM+".PanelOpen")=="True": key(ESC); time.sleep(.2); 
if G(CLM+".PanelOpen")=="True": key(ESC); time.sleep(.2)
sh("g5"); st("  line gone")
ty('edit type three',"g6"); key(ENT); time.sleep(.5); sh("g7"); st("4 edit other spot")
# held button
box("Type one"); sh("g8")
front(); I.point_at(*DEL); time.sleep(.1); safe(); btn(True); time.sleep(.15); key("35"); time.sleep(.2); sh("g9"); st("4 held + /"); btn(False); time.sleep(.3); sh("g10"); st("4 let go")
click(*DEL); time.sleep(.2); sh("g11"); st("4 click Delete")
said(p,r"ommand line:|Practice:|xception|HUD"); sheet("G3",c=3,w=800)
