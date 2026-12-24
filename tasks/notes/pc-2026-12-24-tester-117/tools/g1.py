from h import *
PM="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"; CK=PM+"._clock"; OD="C:/Users/user/AppData/Local/Temp/claude/s/063503476053/scratchpad/live"
def lp(n="An6"): R(["call static:System.Reflection.Assembly LoadFrom C:/Users/user/AppData/Local/Temp/claude/s/063503476053/scratchpad/an/out/%s.dll"%n,"set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear"])
def cheat(): R(["set static:Cheats %s true"%k for k in("GodMode","InfiniteEnergy","NoEnemies","Creative")]+["tab close"])
def on(): return G(PM+"._camOn")=="True"
def watch(spot):
    if on(): esc()
    R(["tab close","select "+spot,"go "+spot,"wait 2","call %s.ToggleReplayCamera"%PM])
    for _ in range(20):
        if on(): break
        time.sleep(.2)
    if not on(): raise SystemExit("WATCH did not open: "+"; ".join(log(max(0,os.path.getsize(q.LOG)-6000),"eplay camera|Loaded")[-4:]))
    print("cam",on(),"T",G(CK+".T"),"of",G(CK+".Duration"),flush=True)
def esc(): R(["call %s.ToggleReplayCamera"%PM,"wait 1"])
def seek(t,p=None): R(["set %s._camSnap true"%PM,"set %s.T %s"%(CK,t)]+([] if p is None else ["set %s.Paused %s"%(CK,str(p).lower())]))
def free(x,y,z,p=18,yw=270): R(["set %s._camView Free"%PM,"wait .3","call %s._replayCam.Place %s,%s,%s %s %s"%(PM,x,y,z,p,yw),"wait .3"])
KI=("rabbit","deer","tortoise","boar","raccoon","squirrel")
def put(cx=650,cz=-693):
    for s in (1,-1):
        for i,k in enumerate(KI): print("  ",R(["call static:An6 Put %s %.1f %.1f"%(k,cx-10+4*i,cz+s*(14+2.4*i))]).split("returned")[-1].split("\n")[0][:80])
def rec(tag,secs,r=90): R(["call static:An6 Rec %s/%s.an %s %s"%(OD,tag,secs,r)])
def phase(spot,tag,secs=60):
    p=os.path.getsize(q.LOG); watch(spot); free(690,110,-693); put(); S(tag+"0",w=900); rec(tag,secs); time.sleep(secs+1.5)
    print("T",G(CK+".T"),"paused",G(CK+".Paused")); S(tag+"1",w=900); esc(); print("\n".join(log(p,"live animals|xception|actors")[-8:]))
if __name__=="__main__":
    a=sys.argv[1:]; lp(); cheat(); print(R(["where"])[-200:]); phase(a[0],a[1],int(a[2]) if len(a)>2 else 60)
