"""die6.py <tag> <spot> <how> <delay> [book]: a death, a restart <delay> s later, then what is left of it for 20 s"""
from R import *
import sys
LPx="static:TheForest.Utils.LocalPlayer"; ST=["get %s Stats.Health"%LPx,"get %s Stats.Dead"%LPx,"get %s Stats.DeadTimes"%LPx,"get %s Stats.AirBreathing.CurrentLungAir"%LPx,"get %s Inventory.CurrentView"%LPx,"get %s FpCharacter.enabled"%LPx,"get static:TheForest.Utils.Scene Cams.DeadCam.activeSelf","get player Transform.position"]
KEY="key" in sys.argv
import subprocess
HK=subprocess.Popen([sys.executable,"-u","-c","import h,sys,time\nh.front(); print('ready',flush=True)\nfor l in sys.stdin:\n  t=time.time(); h.key(l.strip()); print('key %s took %.2f focus %s'%(l.strip(),time.time()-t,h.I.game_focused()),flush=True)"],cwd=os.path.abspath("../../t/tools"),stdin=subprocess.PIPE,stdout=subprocess.PIPE,text=True) if KEY else None
if KEY: print(HK.stdout.readline().strip())
def f7(c="13"): HK.stdin.write(c+"\n"); HK.stdin.flush(); print("now",time.strftime("%X"));print(HK.stdout.readline().strip(),vals(q(ST)))
def vals(t): return " ".join(re.sub(r"\s+\(.*?\)$","",x.split(" = ")[-1].split("  (")[0]) for x in val(t).split(" / "))
KILL={"shark":["call player PlayerStats.HitShark 55","wait .3","call player PlayerStats.HitShark 55"],
 "fall":["call player PlayerStats.Hit 500 true Physical"]}
def main(tag,spot,how,delay,book=False,cmd="restart",kill=None):
    pos=os.path.getsize(quick.LOG)
    q(["set BepInEx_Manager OverlayPlugin._host._modules[deathtools]._godModeCfg.Value false","set static:Cheats GodMode false","set static:Cheats NoEnemies true","tab close"]+([cmd+" "+spot,"waitidle 20","wait 1.5"]),60)
    if book: q(["press SurvivalBook","wait 2.2"]); 
    print("before",vals(q(ST)))
    if how=="drown":
        q(["set %s Stats.AirBreathing.CurrentLungAir 2"%LPx,"set %s Stats.Health 25"%LPx]); t0=time.time()
        while float(vals(q(ST[:1])).split()[0])>=1 and time.time()-t0<40: time.sleep(.15)
        print("died after %.1f s"%(time.time()-t0)); KILL[how]=[]
    L=list(kill or KILL[how]); q(L+["wait %.1f"%delay]+["shot %s_dead"%tag]+["wait .1"],60); print("dead  ",vals(q(ST)))
    (f7() if KEY else None); q(([] if KEY else [cmd+" "+spot])+["waitidle 20","wait 1.2","shot %s_back"%tag,"wait .1"],90); print("back  ",vals(q(ST)))
    # controls: walk, look, jump, inventory
    a=vals(q(["get player Transform.position"])); q(["axis Vertical 1 .6","wait .8"]); b1=vals(q(["get player Transform.position"]))
    y0=val(q(["get camera Transform.eulerAngles"])); q(['axis "Mouse Y" 1 .15',"wait .4"]); y1=val(q(["get camera Transform.eulerAngles"])); q(['axis "Mouse Y" -1 .15',"wait .4"]); y2=val(q(["get camera Transform.eulerAngles"]))
    q(["press Jump","wait .25"]); j=vals(q(["get player Transform.position"])); q(["wait 1"])
    q(["press Inventory","wait 1.3","shot %s_bag"%tag,"wait .1"]); v=vals(q(["get %s Inventory.CurrentView"%LPx])); q(["press Inventory","wait 1"])
    print("walk",a,"->",b1,"jump",j,"\nlook",y0[-40:],y1[-40:],y2[-40:],"bag",v)
    if book: q(["press SurvivalBook","wait 2.2","shot %s_book"%tag,"wait .1","press SurvivalBook","wait 1.6"]); print("book again ",vals(q(ST)))
    for _ in range(3): time.sleep(4); print("later ",vals(q(ST)))
    q(["shot %s_end"%tag,"wait .1","get static:UnityEngine.Application loadedLevelName"])
    log(pos,r"Death \(|ended the game|death count|xception|\[Error|Restart '|death:",300)
    o=Image.new("RGB",(1920,540*2))
    ns=["dead","back","bag","end"]+(["book"] if book else [])
    if book: o=Image.new("RGB",(1920,540*3))
    for i,n in enumerate(ns): o.paste(Image.open(BR+"\\%s_%s.png"%(tag,n)).convert("RGB").resize((960,540)),(i%2*960,i//2*540))
    o.save("../out/%s.jpg"%tag,quality=80)
if __name__=="__main__": a=sys.argv; main(a[1],a[2],a[3],float(a[4]),"book" in a[5:],"go" if "go" in a[5:] else "restart")
