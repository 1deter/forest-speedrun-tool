from hold import *
exec(open("g3.py").read().split("p=pos()")[0].split("import *",1)[1])
p=pos()
for _ in range(4):
    if G(CLM+".PanelOpen")!="True": break
    key(ESC)
box("Type one"); front(); I.point_at(1193,566); time.sleep(.1); safe(); btn(True); time.sleep(.15); key("35"); time.sleep(.2); btn(False); time.sleep(.3); st("held, let go")
typ("hud speed"); sh("h1"); click(1193,566); sh("h2"); st("click Delete beside")
B("tab close") if 0 else None
key(ESC); time.sleep(.3); sh("h3"); st("esc: box gone"); said(p,r"ommand line:|Practice:|xception"); sheet("G4",c=3,w=640)
