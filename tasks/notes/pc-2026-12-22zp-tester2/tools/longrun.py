"""longrun.py <tag>: a run of over 2 minutes at t16 surf: fight, a wall placed early and finished late, a second wall, stairs; live shots with run times; what stands on disk right after the finish"""
import b,sys,re,os,glob,json,time,quick,shutil
tag=sys.argv[1]; n=open("n.txt").read().strip(); P="call static:RD"+n; S="s-16a000000001"; R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"+"\\"+S
E="get BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder.Elapsed"
def q(L,t=60): return b.run("\n".join(L),t)
def el(bl):
    v=[float(m[1]) for c,r in bl if c==E for m in [re.search(r"= (-?[\d.]+)"," ".join(r))] if m]; return v[-1] if v else -1
T={}
def shot(nm): t=el(q(["wait .25",E,"shot "+nm,"wait .1"])); T[nm]=t; print(nm,round(t,2),flush=True)
def until(t):
    while True:
        e=el(q([E])); 
        if e>=t or e<0: return
        time.sleep(min(1,t-e))
def tp(x,z,y,p=5): q(["tp %s 95.3 %s %s %s"%(x,z,y,p),"wait .4"])
def wall(yaw,build):
    q([P+"Bu Make WallEx","wait .8","press Fire1","wait .4","tp 650 95.3 -684 %d 25"%(yaw+30),"wait .7","press Build","wait 1.2"]); r=q([P+"Bu ListC"]); print("blueprints",r[0][1][0][:200])
    if build: r=q([P+"Bu Build","wait .8"]); print(r[0][1][0][:160])
pos=os.path.getsize(quick.LOG); old=set(glob.glob(R+r"\*"))
q(["set static:Cheats GodMode true","set static:Cheats NoEnemies false","set static:TheForest.Utils.LocalPlayer Stats.Fullness 1","tab close","select "+S,"restart "+S,"waitidle 20","wait 1.5"])
tp(650,-684,270,25); wall(270,False); shot("l0")
q([P+"Tr WakeAll 75"]); until(14)
pts=[(655,-688,0),(648,-694,60),(640,-700,30),(646,-690,200),(652,-684,120),(655,-690,300)]
def fight(to,k):
    i=0
    while el(q([E]))<to: tp(*pts[(i+k)%6]); time.sleep(2.2); i+=1
fight(26,0); shot("l1"); tp(650,-684,30,25); wall(30,True); shot("l2")
fight(48,2); shot("l3"); print(q([P+"Fx Kill mutant_male"])[0][1][0][:120]); q(["wait .8"]); shot("l4")
fight(66,4); tp(650,-684,285,10); r=q([P+"Bu ListC",P+"Bu Build","wait .8"]); print(r[0][1][0][:120],r[1][1][0][:120]); shot("l5")
fight(88,1); shot("l6"); print(q([P+"Fx Kill mutant_female"])[0][1][0][:120]); fight(108,3); tp(650,-684,285,5); shot("l7")
fight(124,5); tp(650,-684,40,5); shot("l8"); until(131)
q(["set static:ForestOverlay.Game.FrameTimer SpikeMs 10","call static:ForestOverlay.Game.FrameTimer Spikes"])
q(["tp 650 97 -620 180","wait .6"]); ls=[(os.path.basename(f),os.path.getsize(f)) for f in set(glob.glob(R+r"\*"))-old]; print("0.6 s after the finish:",ls)
r=q(["call static:ForestOverlay.Game.FrameTimer Spikes","set static:ForestOverlay.Game.FrameTimer SpikeMs 25","shot l9","wait .4"]); print("spikes"," / ".join(r[0][1])[:500])
json.dump({"T":T,"f":ls and [R+"\\"+f for f,_ in ls]},open("../out/%s.json"%tag,"w")); time.sleep(4)
print("5 s:",[(os.path.basename(f),os.path.getsize(f)) for f in set(glob.glob(R+r"\*"))-old])
for l in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"xception|\[Error|\[Warn|Upload|finished|Run|Replay actors|saved|pack",l) and "Bridge #" not in l: print("LOG",l[:260])
