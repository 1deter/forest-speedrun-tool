"""watch506.py <tag>: WATCH the cost run on a fresh load: frame times before, at and after the light"""
import sys; T_=sys.argv[1]; sys.argv=["x",T_]
src=open("cost506.py").read(); exec(src[:src.index("R([\"set static:Cheats GodMode")])
R(["set static:Cheats GodMode true","set static:Cheats NoEnemies true","set static:TheForestAtmosphere Instance.TimeOfDay 20","set static:ForestOverlay.Game.FrameTimer SpikeMs 12","call %s.Reload"%RW,"tab close","select "+ID,"go "+ID,"wait 3"],60)
C=RT+"._clock"; RM="BepInEx_Manager OverlayPlugin._host._modules[%s]"
for m in ("runtimer","practicerun","replay","recordings"):
    t=R(["get %s._camOn"%(RM%m)]); 
    if "_camOn = " in t: MM=RM%m; break
else: print(t[-300:]); raise SystemExit
print("module",m); R(["call %s.ToggleReplayCamera"%MM,"wait 1"]); print("camOn",G(MM+"._camOn"),"length",G(MM+"._clock.Duration")); R(["set %s._clock.T 0.3"%MM,"wait .3"]); R([SPK])
for i in range(4):
    a=G(MM+"._clock.T"); series("T %s"%a,5)
    if i==1: S("w506_"+tag,w=900); R([SPK])
R(["call %s.ToggleReplayCamera"%MM,"wait 1"]); print("camOn",G(MM+"._camOn")); print("\n".join(x for x in log(p0,"fires|xception|flame|bush")[-10:])); print("plants",len(plants()))
