"""qload.py <n>: a savestate quick load during a replay (t19r, 30 m away), then Esc; and a second WATCH"""
import b,sys
n=sys.argv[1]; R="call static:RD%sRep "%n; P="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
Q=[("body",R+"Body"),("fig",R+"Fig"),("grid","get static:TheForest.Utils.Scene HudGui.Grid.transform.localPosition.x"),("cam","get %s._camOn"%P),("god","get static:Cheats GodMode"),("status","get %s._timer.Status"%P),("at","player")]
def st(t): return ["echo "+t]+[c for _,c in Q]
W=R+"Watch C:/ForestCopies/t19/runs/act2.run none"
L=["go s-7e572a000001","wait 1","tp 622 96 -705 90","wait 1.5","capture t19r","waitidle 30","restart s-7e572a000001","wait 1.5",W,"wait 1.5"]+st("in")+["restore t19r","waitidle 30","wait 1.5"]+st("after the quick load")+["shot u0","wait .2","call %s.EndReplayCamera Esc"%P,"wait 1"]+st("after Esc")+["shot u1","wait 0.2","press Jump 3","wait .25","get static:TheForest.Utils.LocalPlayer Rigidbody.velocity.y","restart s-7e572a000001","wait 1.5",W,"wait 1","call %s.EndReplayCamera Esc"%P,"wait .5"]+st("a second replay, ended")
d={c:k for k,c in Q}
for c,r in b.run("\n".join(L),70):
    if c.startswith("echo"): print("--",c[5:])
    elif c.startswith(("get","call","player")): print("  ",d.get(c,c[-40:]),"|"," / ".join(x for x in r if not x.startswith("ok (")).split("modules[practicerun].")[-1][:130])
