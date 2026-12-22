"""recs.py <spot no,..> [curve]: a real walked run at each spot, a wavy one; prints finish and the drawn line's clearance"""
import b,sys,re
P="call static:RD306"; T={"8":7,"1":8,"2":7,"3":12,"4":0,"5":7,"6":10,"7":4}
W=float(sys.argv[2]) if len(sys.argv)>2 else 0.5
for s in sys.argv[1].split(","):
    sp="s-28a00000000"+s; L=["set static:Cheats GodMode true","select "+sp,"restart "+sp,"waitidle 20","wait 1.3"]
    if s=="4": L+=["press Take 4","wait 1.6","axis Vertical 1 4.3","wait 4.6"]
    if s=="6": L+=["hold Crouch 14","wait 0.6"]
    if s!="4": L+=["axis Vertical 1 %d"%T[s]]
    for i in range(int(T[s]/1.6)): L+=["axis Horizontal %.1f 0.8"%W,"wait 0.8","axis Horizontal %.1f 0.8"%-W,"wait 0.8"]
    L+=["wait 0.6","release all","shot rec"+s,"player","get BepInEx_Manager OverlayPlugin._host._modules[practicerun]._timer.Status"]
    L+=["restart "+sp,"waitidle 20","wait 1",P+"Li Lines",P+"Li Line ref C:/ForestCopies/t28/out/line%s.txt"%s]
    print("==",s)
    for c,r in b.run("\n".join(L),60):
        t=" / ".join(r)
        if c.startswith(("player","get","call")) or "rror" in t: print("  ",t.split("returned")[-1][:330])
