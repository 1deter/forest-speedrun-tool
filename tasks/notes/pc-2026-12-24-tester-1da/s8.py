from d import *
LP="static:TheForest.Utils.LocalPlayer"
PX=r"xception|MoveWatch|ended|runner back|Replay camera: (on|off|not)|not put|Run '|refus|areas after"
def go(name,c,ns=(),pat=PX,tm=60):
    p=log_size(); t=bridge(c,tm); print("==",name,held(t),re.findall(r"(?:_camOn|IsInCaves|smoothLock|ignoreOceanTriggers|enteringACave) = (\w+)",t),[l for l in t.splitlines() if "error" in l]); print("\n".join(raw(t))); lg(p,pat,260); return t
W1=[CL("watch zz state"),"wait 2.5","get %s._camOn"%RM,"call %s.ToggleReplayCamera"%RM,"wait 1.2","player"]
def c1(): # step 7 other cave
    go("cave 5 on foot, tp to cave 1, out by its door, WATCH",["restore q3cave2","wait 1","axis Vertical 1 1","wait 1","tp 75.2 82.2 653.44 90","wait 3","player","shot o0","press Take","wait .6"]+W1+["shot o1","wait 1",HELD,CAVES])
def c2(): # empty hands
    go("empty hands",["restore q3surf","wait 1","call %s Inventory.StashEquipedWeapon false"%LP,"wait 1.5",HELD]+IN+[HELD,"press Take","wait .6"]+W1+["wait 2",HELD,"shot o2"])
def c3(): # lighting switch door
    go("a door in cave 2 that keeps the light",["tp -314.29 47.5 941.0 140","wait 3","player",CAVES,"shot o3","press Take","wait .6",CAVES]+W1+["wait .5",CAVES,"shot o4","player"])
def c4(): sheet(["o0","o1","o2","o3","o4"],"O",3,560)
if __name__=="__main__":
  for f in sys.argv[1:]: globals()[f]()
