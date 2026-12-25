from rk2 import *
# 5.6: 1366x768, two notices, F2 in the wait, F7 with F2 open; then a pause menu open and shut in the wait
front(); bind("restartCheckpoint","None"); bind("goToSpot","F7")
try:
    R("call static:UnityEngine.Screen SetResolution 1366 768 false","wait 2","tab close"); front()
    R("restart r5in","waitidle 10","notice A second notice, long enough to be seen","wait .3","shot n0")
    keys([(0,"F2",1),(.06,"F2",0)]); time.sleep(.5); R("shot n1"); print("F2 open; ",state())
    keys([(0,"F7",1),(.06,"F7",0)]); time.sleep(.6); R("shot n2"); print("F7 with F2 open; ",state(),pos())
finally: up(); R("call static:UnityEngine.Screen SetResolution 1920 1080 false","wait 2")
front(); shot("n0","n1","n2")
