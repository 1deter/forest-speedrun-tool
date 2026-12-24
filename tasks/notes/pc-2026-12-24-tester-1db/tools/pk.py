from bk import *
def own():
    o=[]
    for n in ("Axe_Plane_High","TimmyDrawing_10_PickUp"):
        r=R(["find "+n]); h=re.search(r"^(#-?\d+)  ",r,re.M)
        if not h: o.append((n,"gone")); continue
        q=R(["inspect "+h.group(1)]); c=re.search(r"(#-?\d+) Trigger",q); i=G("%s PickUp._itemId"%c.group(1)); o.append((n,c.group(1),i,R(["call static:TheForest.Utils.LocalPlayer Inventory.Owns %s false"%i])[-160:].split("returned")[-1][:12]))
    return o
if __name__=="__main__":
    ow=own(); print(ow); h=ow[1][1]
    open(os.path.join(SEG,"zz-rain.txt"),"a").write("\n[segment]\nid       = zzp\nname     = zzp\ncategory = zz\nspawn    = 650 95.05 -693 270 0\nstart    = box 650 95 -693 3 60 3\nend      = box 600 95 -693 3 200 30\n"); R(["call %s.Reload"%PR,"go zzp","wait 2","select zzp"]); m=mark()
    z("call static:Zp1 Go 635 -693 20",show=False); R(["wait 1","tp -823 112 879 315","wait 5","shot pk0"]); print("T take",G(M+"._timer.Run.Recorder.Elapsed"))
    z("call %s PickUp.Collect"%h); time.sleep(5); R(["shot pk1"]); print(own())
    R(["tp 635 95 -693 270","wait .7"]); z("call static:Zp1 Go 597 -693 20",show=False); time.sleep(3); since(m,"finished|aborted")
