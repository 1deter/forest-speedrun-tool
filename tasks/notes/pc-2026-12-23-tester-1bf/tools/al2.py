from al1 import *
PR="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"; RI="call static:TheForest.Utils.LocalPlayer Inventory.RemoveItem "
def resume(tag):
    p=os.path.getsize(q.LOG); print(R(["call %s.RestartFromCheckpoint 0"%PR,"wait .5","waitidle","wait .8"],120)[-160:]); print("wait",smp(3,.3)); R(["axis Vertical 1 .1"]); print("moved",smp(12)); S(tag,w=900)
    print("\n".join("  "+x[:200] for x in log(p,"checkpoint|\\[Warn|xception|with a load|with load") if "Site" not in x))
def finish(spot):
    p=os.path.getsize(q.LOG); R(["restart "+spot,"waitidle","wait .8","axis Vertical 1 .9","wait 2.5"],100); print("walked",smp(1),P())
    for i in(80,48): R([RI+"%d 1 true false"%i,"wait .8"]); print("removed",i,smp(1))
    R(["axis Vertical 1 .6","wait 2"]); print(P()); S("fin",w=900); print("\n".join("  "+x[:200] for x in log(p,"checkpoint \\d|inished|saved|xception|finish")))
if __name__=="__main__":
    a=sys.argv[1]
    if a=="res": R(["select zzal","restart zzal","waitidle","wait .5"]); resume("c1")
    if a=="fin": finish("zzal")
