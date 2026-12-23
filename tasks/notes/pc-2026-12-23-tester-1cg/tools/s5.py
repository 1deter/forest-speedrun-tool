from s3 import *
import s3,sys
sys.path.insert(0,r"..\..\t\tools")
F="C:/Users/user/AppData/Local/Temp/claude/s/007227396162/scratchpad/keep/ce/20261223_170854_42.275.run.fpk"
AH="%s._barAutoHideCfg.Value"%M; A="get %s._barAlpha"%M; C="get %s._cursorFree"%M; U="call BepInEx_Manager OverlayPlugin.ToggleAllUi"
print(ask("~Rep Watch %s s-28a000000008"%F)[:60]); time.sleep(4.5)
n=[0]; lab=[]
def sh(l): lab.append(l); n[0]+=1; return ["shot g%d"%(n[0]-1),"wait .05"]
R_q=q; from h import *
import h
def Q(L): print(" | ".join(x for x in val(h_q(L)).split(" / ") if x)[:260])
h_q=R_q
Q(["~Rep At 26.5 FirstPerson 1","wait .5",A]+sh("bar away")+["find ForestOverlay_Card"])
click(960,300,"right"); time.sleep(.35); Q([A,C]+sh("right click: cursor free")+["wait 4",A]+sh("cursor free 4 s"))
click(960,300,"right"); time.sleep(.2); Q([C]); time.sleep(4.2); Q([A]+sh("cursor held again, bar away"))
key("3C"); time.sleep(.6); Q([A]+sh("F2 open")); key("3C"); time.sleep(.3); Q([A]+sh("F2 closed +.3 s")); time.sleep(4); Q([A]+sh("F2 closed +4 s"))
Q(["set %s false"%AH,"wait 5",A]+sh("Auto-hide bar off, 5 s")+[U,"wait .4",A]+sh("off + hide-all key")+[U,"wait .4",A]+sh("shown again")+["set %s true"%AH,"wait 5",A]+sh("Auto-hide on again, 5 s"))
Q(["set %s._replayPromptsCfg.Value false"%M,"~Rep Stop","wait 1"])
