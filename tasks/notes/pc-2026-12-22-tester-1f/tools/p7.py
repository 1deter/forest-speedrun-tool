from h import *
f=lambda k:V(R(["get BepInEx_Manager OverlayPlugin._host._modules[runtimer].%s.Value"%k]),"Value")
RTM="BepInEx_Manager OverlayPlugin._host._modules[runtimer]"
print("after relaunch: P",f("_panelOpacity"),"C",f("_compactOpacity"),f("_lookCfg"),V(R(["get %s.AutoTiming"%RTM]),"AutoTiming"))
C=(1900,0,2560,420)
R(["call %s.FreeStartStop"%RTM,"wait 1.2","call %s.FreeSplit"%RTM,"wait .7"])
for i,(l,b) in enumerate((("PANEL",0),("PANEL",86),("COMPACT",0),("COMPACT",86))):
    R(["setting edit.timer.look "+l,"setting edit.timer.backdrop %d"%b,"wait .8"]); S("f%d"%i,C,w=500,pre=[])
R(["setting edit.timer.look PANEL","setting edit.timer.backdrop 70","setting edit.timer.look COMPACT","setting edit.timer.backdrop 20","wait 1"])
R(["tab practice","wait .5"]); cl(1186,44); time.sleep(.5); cl(285,253); time.sleep(.5); S("f4")
