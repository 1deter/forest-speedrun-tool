"""five.py <n> <way>...: item 3, a replay of act2 (surface) left by end|esc|go|restart|quick; state before, in, after"""
import b,sys,re
n=sys.argv[1]; M="BepInEx_Manager OverlayPlugin._host._modules"; P=M+"[practicerun]"; R="call static:RD%sRep "%n; SP="s-7e572a000001"
Q=[("body",R+"Body"),("fig",R+"Fig"),("grid x","get static:TheForest.Utils.Scene HudGui.Grid.transform.localPosition.x"),("cam","get %s._camOn"%P),("god","get static:Cheats GodMode"),("view","get static:TheForest.Utils.LocalPlayer Inventory.CurrentView"),("held","get static:ForestOverlay.Game.GameActions ReplayHeld")]
ACT=["press Jump 3","wait 0.25","get static:TheForest.Utils.LocalPlayer Rigidbody.velocity.y","wait 1.3","press Inventory 2","wait 0.8","get static:TheForest.Utils.LocalPlayer Inventory.CurrentView"]
CLOSE=["press Inventory 2","wait 0.8"]
def st(t): return ["echo "+t]+[c for _,c in Q]
OUT={"end":[R+"Seek 9999","wait 1.5"]+st("at the last frame")+["call %s.ToggleReplayCamera"%P,"wait 0.8"],"esc":["call %s.EndReplayCamera Esc"%P,"wait 0.8"],"go":["go s-16a000000001","wait 1.5"],"restart":["restart "+SP,"wait 1.5"],"quick":["restore t19q","waitidle 30","wait 1.5"]}
for w in sys.argv[2:]:
    L=["restart "+SP,"wait 1.5"]+st("before")+[R+"Watch C:/ForestCopies/t19/runs/act2.run none","wait 2"]+st("in")+["echo act-in"]+ACT+["shot w_%s0"%w,"wait .2"]+OUT[w]+st("after")+["shot w_%s1"%w,"wait .2","echo act-after"]+ACT+CLOSE
    print("=====",w)
    for c,r in b.run("\n".join(L),100):
        t=" / ".join(x for x in r if not x.startswith("ok (") and "__done" not in x)
        if c.startswith("echo"): print("--",c[5:])
        elif c.startswith(("get","call")): print("   ",dict((v,k) for k,v in Q).get(c,c[-45:]),"|",re.sub(r".*returned|^[\w.]+ = ","",t)[:230])
        elif "rror" in t or c.startswith(tuple(x.split()[0] for x in ("restore","waitidle"))): print("   ",c,"|",t[:200])
