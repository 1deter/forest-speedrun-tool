from wt import *
import z; z.PRE="u"
AB=lambda:(R(["call BepInEx_Manager OverlayPlugin._host._modules[runtimer].AbortRun"]),time.sleep(.3))
if OPEN()=="True": key(ESC); time.sleep(.6)
AB(); p=pos(); watch(hold=.8); key("39"); st("WATCH, paused"); key(F2); time.sleep(.6); st("F2 in replay"); ck(886,28); time.sleep(.6); st("EDIT HUD in replay")
key("48"); time.sleep(.2); st("UP in edit"); key(ESC); time.sleep(.6); st("ESC 1"); key(ESC); time.sleep(1); st("ESC 2"); key(ESC); time.sleep(1.2); st("ESC 3"); L(p); sheet(3)
