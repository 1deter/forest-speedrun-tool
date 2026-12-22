from wt import *
import z; z.PRE="q"
RES(1920,1080)
key("35"); time.sleep(.8); st("slash"); ck(42,210); time.sleep(.7); st("EDIT HUD"); ck(120,77); time.sleep(.6); st("Timer page")
key(ESC); time.sleep(.6); key(ESC); time.sleep(.6); st("ESC twice"); 
for _ in range(2):
    if OPEN()=="True" : key(ESC); time.sleep(.6)
key(F2); time.sleep(.8); st("F2 after"); key(ESC); time.sleep(.6)
# replay with no saved start, then live input overlay and an attack
R(["select zzt73","tab practice","wait .4"]); has_watch() or ck(630,206); time.sleep(.3); ck(800,510); time.sleep(1.5); st("replay"); key(ESC); time.sleep(1.4)
dn("11"); time.sleep(.3); S("qk",crop=(0,780,340,1080),w=340,wait=.02); up("11")
front(); I.mouse(0,0,0,2); time.sleep(.1); I.mouse(0,0,0,4); time.sleep(.2); st("attack"); print(G(LP+" ScriptSetup.pmControl.ActiveStateName")); sheet(3)
