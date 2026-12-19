import os,sys,time,re
from br import run
SD=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ParitySampler"
LOG=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\LogOutput.log"
MC="static:TheForest.Utils.Scene MutantControler."
CYCLE=["fields static:UnityEngine.Random state"]*13+["get static:UnityEngine.Time timeSinceLevelLoad","get "+MC+"allSkinnySpawns.Count"]
def path(label,n):
    os.makedirs(SD,exist_ok=True)
    open(os.path.join(SD,"path.txt"),"w",encoding="utf-8").write("%s\n%d\n"%(label,n))
def final_lines():
    L=["fields static:UnityEngine.Random state","get static:UnityEngine.Time timeSinceLevelLoad","get static:UnityEngine.Time frameCount",
       "get "+MC+"activeCannibals.Count","get "+MC+"allSkinnySpawns.Count","get "+MC+"allWorldSpawns.Count","get "+MC+"allSleepingSpawns.Count","get "+MC+"spawnCounter",
       "get player Transform.position.x","get player Transform.position.y","get player Transform.position.z"]
    for i in range(6):
        b="get "+MC+"allSkinnySpawns[%d]."%i
        L+=[b+"spawnMutants.amount_female_skinny",b+"spawnMutants.amount_male_skinny",b+"spawnMutants.leader",b+"spawnMutants.sleepingSpawn",b+"spawnMutants.allMembers.Count",b+"Transform.position"]
    return L
def tool(tag,n,marker,pre=(),nread=3300,tail=()):
    path(tag,n)
    lines=list(pre)+["newrun any-newgame-test Normal "+marker]+CYCLE*(nread//15)+list(tail)
    return run(lines,timeout=240,save="%s-%d.out"%(tag,n))
def vanilla(tag,n,site,pre=(),nread=5400,late=(),presses=6):
    path(tag,n)
    T="TitleSceneMain/TitleScreen TitleScreen."
    H="planecrash_ANIM_crash/HullTop/Hull planeCrashHeight."
    lines=list(pre)+["call "+T+"OnSinglePlayer","wait 1","call "+T+"OnNewNormalGame"]
    lines+=["set "+H+"overrideCrashSite true","set "+H+"setCrashSite %d"%site]*14
    lines+=list(late)
    for i in range(presses): lines+=["press Jump 2","get static:Clock planecrash"]
    lines+=CYCLE*(nread//15)
    return run(lines,timeout=300,save="%s-%d.out"%(tag,n))
def final(tag,n):
    a=run(final_lines(),timeout=60)
    f=run(["find mutantSpawner(Clone) max=20"],timeout=30)
    hs=re.findall(r"^(#-?\d+)\s+(\S.*?)\s+\(([-\d., ]+)\)",f,re.M)
    L=[]
    for h,name,pos in hs:
        for fld in("amount_female_skinny","amount_male_skinny","leader","sleepingSpawn","allMembers.Count","alreadySpawned","enabled"):
            L.append("get %s spawnMutants.%s"%(h,fld))
        L.append("get %s Transform.position"%h)
    b=run(L,timeout=60) if L else ""
    out=a+"\n==FIND\n"+f+"\n==SPAWNERS\n"+b
    open("%s-%d.final"%(tag,n),"w",encoding="utf-8").write(out)
    return out
def wait_control(timeout=60):
    end=time.time()+timeout
    while time.time()<end:
        try:
            s=open(os.path.join(SD,"state.txt"),encoding="utf-8").read()
            if re.search(r"control\s*=\s*(true|True|1)",s) or "control=true" in s.replace(" ","").lower(): return s
        except OSError: pass
        time.sleep(0.5)
    return None
if __name__=="__main__":
    kind,tag,n=sys.argv[1],sys.argv[2],int(sys.argv[3])
    if kind=="tool":
        tool(tag,n,sys.argv[4],pre=[x for x in sys.argv[5:]])
    elif kind=="vanilla":
        vanilla(tag,n,int(sys.argv[4]),late=[x for x in sys.argv[5:]])
    time.sleep(3)
    print(open(os.path.join(SD,"state.txt"),encoding="utf-8").read())
    final(tag,n)
if __name__=="__main__" and kind=="final": final(tag,n)
if __name__=="__main__" and kind=="pin":
    marker,seed=sys.argv[4],int(sys.argv[5])
    path(tag,n)
    lines=["newrun any-newgame-test Normal "+marker]+CYCLE*40+["set static:UnityEngine.Random seed %d"%seed]*1900+CYCLE*40
    run(lines,timeout=240,save="%s-%d.out"%(tag,n))
    time.sleep(4)
    print(open(os.path.join(SD,"state.txt"),encoding="utf-8").read())
    final(tag,n)
