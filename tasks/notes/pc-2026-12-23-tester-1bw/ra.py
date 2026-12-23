from R import *
S="s-28a000000008"; tag="ra"; LP="static:TheForest.Utils.LocalPlayer Inventory."
GN="ExLog_WallDefensiveGateTrigger(Clone)"; GA="get %s WallDefensiveGate._target1.localEulerAngles"%GN
def wall(x,z1,z2): return ["tp %s 95.6 %s 270 20"%(x,z1),"wait .4","~Bu Make WallEx","wait .8","press Fire1","wait .4","tp %s 95.6 %s 270 20"%(x,z2),"wait .6","press Build","wait 1","call Ghost_Ex_WallChunk(Clone) WallChunkArchitect.UpdateAddition Door1","wait .3","~Bu Build","wait .1"]
def gate(x,z): return ["tp %s 95.6 %s 270 0"%(x,z),"wait .4","~Bu Make WallDefensiveGate","wait .8","press Fire1","wait .3","press Build","wait .8","~Bu Build"]
def doors(): return re.findall(r"(#-?\d+)\s+\S*WallDoorBuilt\S*\s+\(([-\d., ]+)\)",val(q(["type WallDoor 90"])))
if __name__=="__main__":
    q(["set static:Cheats GodMode true","set static:Cheats NoEnemies true","call %sStashLeftHand"%LP,"call %sStashEquipedWeapon false"%LP,"tab close","restart "+S,"waitidle 20"])
    if not doors(): say(wall(640,-693,-688)+["wait 1"])
    print(doors())
    r=Script(tag,S)
    r.do("tp 633.2 95.2 -690.6 270 5","wait .5"); r.shot("old door shut",.1); r.do("axis Vertical 1 .7","wait .5"); r.shot("old door pushed",0); r.do("wait .6"); r.shot("through",0); r.do("tp 636 95.3 -688 250 5","wait .4"); r.shot("old door hangs",.3)
    r.do(*gate(672,-697)); r.shot("gate just built",0); 
    for k in range(5): r.do("wait .25",GA)
    r.shot("gate opened itself",0); r.do("wait 2.5",GA)
    r.do(*wall(655,-688,-683)); r.shot("new door built",0); r.do("wait 1"); r.shot("new door later",0)
    r.go(end="wait .1",w=170); print(doors())
