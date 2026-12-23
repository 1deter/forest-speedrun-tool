"""bl.py 1|2|3|4: T-1349's section"""
import sys; W0=sys.argv[1]; sys.argv[1]="-"
exec(open("bk.py").read()); import shutil; w=W0
P="BepInEx_Manager OverlayPlugin._host._modules[practicerun]._timer.Run"; ST=["get %s.Recorder.State"%P,"get %s.Sequence.Next"%P]
D=r"C:\ForestCopies\3\BepInEx\config\ForestOverlay\savestates"; HS=["get static:TheForest.Utils.LocalPlayer Stats.Health","get static:TheForest.Utils.LocalPlayer Stats.Stamina","get static:TheForest.Utils.LocalPlayer Stats.Energy"]
if w=="0":
    go(["restart zb-ground","waitidle 20","wait .5","axis Vertical -1 .4","wait 1",I+"AddItem 29 5 true false null","wait .3",AM(29),"capture zbomb"])
    for i in("zi-chg","zi-plus","zi-cp"): shutil.copy(D+r"\zbomb.fosave",D+r"\segments\%s.fosave"%i)
if w[0]=="1":
    s=w[1:]
    go(["restart "+s,"waitidle 20","wait .3","axis Vertical -1 .4","wait .8"]); act.run("key 1a\nsleep .4")
    go([I+"RemoveItem 29 4 false true","wait .3",AM(29)]+ST+[R+"Watch %sww.run %s"%(X,s),"wait 1.6",AM(29),"shot k0"])
    act.run("key 01 .1\ndown 11\nsleep 1.2\nup 11\nb shot k1"); go([AM(29)]+ST+["get %s.Segment.Id"%P,I+"AddItem 29 1 true false null","wait .3",AM(29)]+ST+["shot k2"])
if w[0]=="2":
    r,s=("feet_a.run","none") if w=="2a" else ("pcave.run","none")
    go(["restart zb-ground","waitidle 20","wait .3","axis Vertical -1 .4","wait .8",I+"AddItem 29 1 true false null",I+"AddItem 56 1 true false null",I+"Equip 56 false","wait 2.2",AM(29),B+"Save",R+"Watch %sww.run zi-chg"%X,"wait 1.4",AM(29),"shot k0",R+"Watch %s%s %s"%(X,r,s),"wait 2.5",R+"State",AM(29),"shot k1"])
    act.run("key 01 .1\nsleep 2.2\nb shot k2"); go([R+"State",B+"Diff",AM(29)]+ST)
if w=="3":
    go(["set static:Cheats GodMode false","go zi-none","waitidle 20","wait .5","set static:TheForest.Utils.LocalPlayer Stats.Health 61","set static:TheForest.Utils.LocalPlayer Stats.Stamina 47","set static:TheForest.Utils.LocalPlayer Stats.Energy 55","wait .2"]+HS+[R+"Watch %scavewet.run s-51a000000004"%X,"wait .3"]+HS+[R+"State","shot k0","go zi-none","waitidle 20","wait .6"]+HS+[R+"State","shot k1","wait 2"]+HS+["set static:Cheats GodMode true"])
if w=="4":
    go(["go zi-none","waitidle 20","wait .5",R+"Watch %sww.run none"%X,"wait 1",R+"State","shot k0"]); act.run("down 11\nsleep .6\nkey 01 .1\nsleep 1.2\nup 11\nb shot k1"); go([R+"State"]+ST)
log(pos)
if w in("5","6"):   # 3 again with the hands and the bag read before; 6 = from a ground spot's replay that plays already
    H="call BepInEx_Manager OverlayPlugin._host._modules[savestates]._bridge.HeldIds"
    go(["restart zb-ground","waitidle 20","wait .3","axis Vertical -1 .4","wait .8","go zi-none","waitidle 20","wait .3",I+"AddItem 29 1 true false null",I+"AddItem 56 1 true false null",I+"Equip 56 false","wait 2.2",H,AM(29),AM(56),"shot k0",R+("Watch %scavewet.run s-51a000000004"%X if w=="5" else "Watch %sww.run s-51a000000003"%X),"wait %s"%(.3 if w=="5" else 1.8),R+"State",H,"shot k1","go zi-none","waitidle 20","wait 3",H,AM(29),AM(56),R+"State","shot k2"])
    log(pos)
