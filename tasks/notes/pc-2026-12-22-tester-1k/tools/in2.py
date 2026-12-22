from h import *
I_="BepInEx_Manager OverlayPlugin._host._modules[inputs]"
if "_colour" not in R(["get %s._colourCfg.Value"%I_]) : print("path?")
key(ESC); time.sleep(.6)
print("open",OPEN()); 
if OPEN()=="True": R(["tab close"])
c0=G("%s._colourCfg.Value"%I_); print("colour",c0)
for n,v in (("red","3"),("blue","Blue")):
    if v: print(R(["set %s._colourCfg.Value %s"%(I_,4 if n=="blue" else 3)])[:300])
    dn("11"); dn("39"); time.sleep(.3); S("c"+n,(0,780,400,1080),w=640,wait=.1); up("11"); up("39"); time.sleep(.3)
