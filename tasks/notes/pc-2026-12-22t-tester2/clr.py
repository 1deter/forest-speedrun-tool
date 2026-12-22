"""clr.py <probe> <spot> <run> [RESPAWN|STAY]: enemies counted live, in WATCH, after it, after restarts"""
import b,sys,re,glob
MID=open("mid.txt").read().strip()
n,sp,run,mode=sys.argv[1:5]; P="call static:RD%s"%n; Q=[P+"En Brief"]
def st(t): return ["echo == "+t]+Q
L=["set static:Cheats GodMode true","setting game.enemies "+("STAY DEAD" if mode=="STAY" else "RESPAWN"),P+"Rep Clears true","restart "+sp,"wait 2.5"]+st("restarted, before the replay")+["shot c0","call BepInEx_Manager OverlayPlugin._host._modules[%s].ToggleReplayCamera"%MID,"wait 1.5"]+st("in the replay 1.5 s")+["wait 2","shot c1"]+st("in the replay 3.5 s")+[P+"Rep Stop","wait 3"]+st("3 s after the end")+["get static:Cheats NoEnemies","restart "+sp,"wait 3"]+st("restart 1 + 3 s")+["shot c2","restart "+sp,"wait 3"]+st("restart 2 + 3 s")+["wait 5"]+st("restart 2 + 8 s")
for c,r in b.run("\n".join(L),110):
    r=[x for x in r if not x.startswith("ok (") and "screenshot" not in x and "__done" not in x]
    if c.startswith("wait") or c.startswith("shot"): continue
    print(c[-60:],"|"," / ".join(r)[:700])
