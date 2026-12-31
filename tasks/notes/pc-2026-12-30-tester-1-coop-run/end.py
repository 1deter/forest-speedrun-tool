# step 5 and 6: python end.py <scripts folder of a93ca2ca1> lab | panel
# As scripts/coop_checks.py's lab() and end(), but in an official run: `tp` is refused there, so the place is set by hand.
import sys,os,re,time,importlib.util
d=sys.argv[1]; sys.path.insert(0,d)
s=importlib.util.spec_from_file_location("cp",d+"/coop-pair.py"); m=importlib.util.module_from_spec(s); s.loader.exec_module(m)
import coop_checks as C
h=m.Side("host",r"C:\ForestCopies\2"); j=m.Side("join",r"C:\ForestCopies\3")
ME,W=C.ME,C.WORLD
def lab(side,dx):
    x,y,z=C.VAULT
    side.do("set static:Cheats GodMode true","set static:Cheats NoEnemies true","set %s Transform.position %.2f,%.2f,%.2f"%(ME,x+dx,y,z),"wait 3")
    row=next(l for l in side.run("type SceneLoadTrigger all")[0][0] if "LoadEndgame" in l)
    door=re.search(r"#-?\d+",row).group(0)
    side.do("call %s GameObject.SetActive true"%door,"call %s SceneLoadTrigger.SetCanLoad true"%door,"call %s SceneLoadTrigger.ForceLoad"%door)
    m.until(side.name+": the lab loaded",60,lambda:"returned True" in "\n".join(side.run("call static:ForestOverlay.Game.EndgameLoader Settled")[0][0]))
    row=next(l for l in side.run("type activateEndCrash all")[0][0] if "TriggerFINISHGAME" in l)
    return re.search(r"#-?\d+",row).group(0)
view=lambda s:s.get(ME,"Inventory.CurrentView")
label=lambda s:s.get(W,"HudGui.MpEndCrashLabel.text")
def vals(r): return [m.value(l[0]) if l and not e else "ERR "+str(e) for l,e in r]
def tail(marks):
    for s in (h,j):
        print("--- %s log"%s.name)
        for l in s.log_since(marks[s]).splitlines():
            if re.search(r"Co-op run:|Run '|Run mode:|Run report|Game event: (end|game-end|all)|xception",l) and "Bridge #" not in l: print("   ",l[:330])
f=r"C:\ForestCopies\t2806\buttons.txt"
if sys.argv[2]=="lab":
    b=[lab(h,0),lab(j,1.5)]; open(f,"w").write(" ".join(b)); print("buttons",b,"views",view(h),view(j)); sys.exit()
b=dict(zip((h,j),open(f).read().split()))
marks={s:s.log_size() for s in (h,j)}
gv="get %s Inventory.CurrentView"%ME
def take(s):
    """asks, then confirms; the seconds from the second hold until his view changed"""
    s.do("set %s activateEndCrash.enabled true"%b[s],"hold Take 1","wait 1.5")
    r=vals(s.run("hold Take 1",*(["wait 0.1",gv]*15)))[2::2]
    n=next((i for i,v in enumerate(r) if v=="EndCrash"),None)
    print("%s takes it: view EndCrash after about %s s of the second hold; label %s"%(s.name,None if n is None else round((n+1)*0.1,1),label(s))); return n
take(h)
for s in (h,j): s.run("shot t2806-end1")
time.sleep(2); print("host alone at the panel: views",view(h),view(j),"labels",label(h),label(j))
h.do("press Esc","wait 0.5"); v=view(h); print("Esc: host's view",v)
if v=="Pause": h.do("press Esc","wait 0.5"); print("second Esc:",view(h))
n=take(h)
# the teammate: complete, then Esc about 0.4 s later
j.do("set %s activateEndCrash.enabled true"%b[j],"hold Take 1","wait 1.5")
t=0.1*((n or 9)+1)+0.4
r=j.run("hold Take 1","wait %.2f"%t,gv,"press Esc","wait 0.3",gv,"get %s HudGui.MpEndCrashLabel.text"%W)
print("teammate confirms, Esc after %.1f s: view before / after"%t,vals(r)[2],vals(r)[5]); time.sleep(1.5)
print("after it: views",view(h),view(j))
tail(marks)
