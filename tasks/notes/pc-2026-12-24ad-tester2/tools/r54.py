from r53 import *
import shutil
CF="static:Cheats"; ST="call static:UnityEngine.Resources Load instantMutantSpawner"
def handle(b): x=re.search(r"#-?\d+",str(b.lines)); return x.group(0) if x else None
def enemy(x,y,z_,n=1):
    h=handle(R(ST)[0]); r=R("set %s spawnMutants.amount_male %d"%(h,n),"set %s Transform.position %s,%s,%s"%(h,x,y,z_),"call static:UnityEngine.Object Instantiate %s"%h,"set %s spawnMutants.amount_male 0"%h)
    return [b.error for b in r if b.error]
def state_(): return [str(v)[-60:] for v in z("get %s %s._timer.Status"%(P,M),"get static:UnityEngine.Time timeScale",show=False)]
HE=["get player PlayerStats.Health","get static:TheForest.Utils.LocalPlayer Inventory.RightHand._itemId","type mutantAI 40 max=3"]
if __name__=="__main__":
    step=A0[0]
    if step=="cap":
        y=gy(650,Z); spot("r5l","650 %.2f -693 270 0"%(y+2.35),"event first-input","box 612 %.2f -693 1 20 20"%y,"restore  = load")
        R("tab close","tp 650 %.2f -693 270"%(y+2.4),"wait 1","call static:TheForest.Utils.LocalPlayer Inventory.Equip 80 false","wait 1.5","press Lighter 5","wait 3","shot l0"); print([said(q) if q.lines else q.error for q in R(*HE[:2])]); capstart("r5l"); shot("l0"); print(R("spots")[0].lines[-3:])
    if step=="go":
        R("set %s GodMode false"%CF,"set %s NoEnemies false"%CF); m=mark()
        for k in range(1):
            print("spawn",enemy(646,93.5,-691,2)); time.sleep(4); print("near",R("type mutantAI 40 max=3")[0].lines[:3])
            R("restart r5l","waitidle 40",timeout=80); r=R("shot l%d"%(k+1),*HE); print([ (b.lines or [b.error])[0][:110] for b in r[1:]]); print(state_())
        since(m,"hands came|held at capture|hit-by|held after|xception|Death")
