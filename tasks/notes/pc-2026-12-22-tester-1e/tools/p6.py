from h import *
RTM="BepInEx_Manager OverlayPlugin._host._modules[runtimer]"
B=(0,90,2560,520)
cl(223,154); time.sleep(.3); S("g1",B,w=1000); cl(135,234); time.sleep(.8); S("g2",B,w=1000)
cl(283,154); time.sleep(.3); S("g3",B,w=1000); cl(164,154); time.sleep(.3); S("g4",B,w=1000)
key(ESC); key(ESC); key(ESC); print(OPEN())
print(R(["call %s.AbortRun"%RTM,"call BepInEx_Manager OverlayPlugin._host._modules[practice].Go" ,"get %s.AutoTiming"%RTM])[:700])
