"""ps.py: T-1670 short 6. WATCH of the pm run as the first thing after a load, and a second time: every frame over 20 ms, by its place after the WATCH"""
from br import *
f,sp=open("lastpm.txt").read().split("\n"); f=Path(f); ab.SPOT=sp; at=json.loads((f/"at.json").read_text()); print("menu opens near",[a for a in at if a[0]in("w","lit","slide")])
lg=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\LogOutput.log"; F="static:ForestOverlay.Game.FrameTimer"
for n in range(3):
    e2e.to_title(t); e2e.load_slot(t,1); M=G.mod(ab.RECORDER)
    G.run("set %s SpikeMs 20"%F,"set static:Cheats GodMode true","set static:Cheats NoEnemies true","tab close","select "+sp,"go "+sp,"wait 2",probe("Stand",650,-708,0),"waitidle 40","wait 4")
    for k in (1,2):
        p=os.path.getsize(lg); r=G.run("call %s Spikes"%F,"wait .3","get static:UnityEngine.Time frameCount","call %s %s.ToggleReplayCamera"%(P,M),"set %s %s._camView FirstPerson"%(P,M),"wait 14","call %s Spikes"%F,"get static:UnityEngine.Time frameCount","get %s %s._clock.T"%(P,M)); f0=int(re.search(r"= (\d+)",r[2].lines[0]).group(1))
        s="\n".join(r[6].lines); print("load",n,"watch",k,"|"," ".join("+%d:%s"%(int(b)-f0,a) for a,b in re.findall(r"(\d+) ms \(frame (\d+)\)",s)),"|",r[7].lines[0],r[8].lines[0],"start",f0,flush=True)
        G.run("call %s %s.ToggleReplayCamera"%(P,M),"wait 3"); time.sleep(2.2)
        for l in open(lg,"rb").read()[p:].decode("utf-8","replace").splitlines():
            if re.search(r"Replay (cards|pause|camera)|hitch|xception|not in the game|were not found",l) and "Bridge #" not in l: print("   ",re.sub(r"^\[\w+\s*:\w+\] ","",l)[:230])
