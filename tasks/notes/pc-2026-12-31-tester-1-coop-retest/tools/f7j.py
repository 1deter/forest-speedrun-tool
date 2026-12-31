# R5: the teammate's F7 with no category picked: python f7j.py <picture>
from lib import *
b=j.log_size(); print("picked category:",repr(j.get("BepInEx_Manager","OverlayPlugin._host._modules[runmode]._pickedCfg.Value")))
print(j.run("call %sStartNewGame F7 Normal planecrashPos1"%RM,"wait 0.4")[0]); pic(sys.argv[1],(j,)); say(j,b)
