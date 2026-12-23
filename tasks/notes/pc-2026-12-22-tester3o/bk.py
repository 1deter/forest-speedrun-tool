"""bk.py: own hands and bag back after a replay: a) spear in the hand, start state without one"""
import act,b,os,re,quick,sys
I="call static:TheForest.Utils.LocalPlayer Inventory."; B="call static:RD542Bag "; R="call static:RD542Rep "; X="C:/ForestCopies/x3/runs/"
AM=lambda i:I+"AmountOf %d false"%i
def go(lines,to=60):
    for c,r in b.run("\n".join(lines),to):
        t=" / ".join(x for x in r if "__done" not in x)
        if c.startswith(("wait","tp","axis","set")) and "rror" not in t: continue
        print(re.sub(r"call static:(RD542|TheForest.Utils.LocalPlayer )","",c)[:60],"=>",re.sub(r"^\w+\(.*?\) returned ","",t)[:420])
def log(pos):
    for l in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
        if re.search(r"hands put back|own bag|bag put back|bag back|xception|\[Error|WATCH|split",l) and "Bridge" not in l: print("LOG",l[24:420])
pos=os.path.getsize(quick.LOG)
w=sys.argv[1]
if w=="a":
    go(["restart s-51a000000003","waitidle 20","wait .5","axis Vertical -1 .5","wait 1","restart zi-cp","waitidle 20","wait .3",I+"AddItem 56 1 true false null",I+"AddItem 57 4 true false null","axis Vertical -1 .5","wait 1",I+"Equip 56 false","wait 2.5",AM(56),AM(57),B+"Save","shot k0",R+"Watch %sww.run s-51a000000003"%X,"wait 2","shot k1",B+"Diff"])
    act.run("key 01 .1\nsleep 2.5\nb shot k2"); go([B+"Diff",AM(56),AM(57),R+"State"])
if w=="b":   # start state with ten sticks more and an axe
    go(["restart zb-ground","waitidle 20","wait .5","axis Vertical -1 .4","wait 1",AM(57),I+"AddItem 57 9 true false null","wait .3",AM(57),"capture zextra"])
    import shutil; D=r"C:\ForestCopies\3\BepInEx\config\ForestOverlay\savestates"; shutil.copy(D+r"\zextra.fosave",D+r"\segments\zb-ground.fosave")
    go([I+"RemoveItem 57 7 false true",I+"AddItem 56 1 true false null",I+"Equip 56 false","wait 2.5",AM(57),B+"Save","shot k0",R+"Watch %sww.run zb-ground"%X,"wait 2","shot k1",AM(57),B+"Diff"])
    act.run("key 01 .1\nsleep 2.5\nb shot k2"); go([B+"Diff",AM(57),R+"State"])
if w=="c":   # a savestate loaded during the replay: its bag stays
    go(["restart zi-cp","waitidle 20","wait .3","axis Vertical -1 .5","wait 1",I+"RemoveItem 57 3 false true",I+"Equip 56 false","wait 2",AM(57),"shot k0",R+"Watch %sww.run s-51a000000003"%X,"wait 1.5","shot k1","restore zextra","waitidle 20","wait 3",AM(57),R+"State","shot k2",B+"Save","wait 4",B+"Diff",AM(57)])
log(pos)
