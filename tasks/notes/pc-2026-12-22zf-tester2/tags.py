"""tags.py rec|look <HIDDEN|FAINT>: three really different walked runs at 't29 tags'; tags from the start pose, walking, and from the side"""
import b,sys,subprocess
S="s-29a000000001"; M="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"; P="call static:RD401"
if sys.argv[1]=="rec":
    L=["set static:Cheats GodMode true","select "+S]
    # A straight; B left bow, runs at first then slow; C right bow, slowest
    for k in "ABC":
        L+=["restart "+S,"waitidle 20","wait 1"]
        if k=="A": L+=["axis Vertical 1 8","wait 5.5"]
        if k=="B": L+=["hold Run 1.3","axis Vertical 1 1.3","axis Horizontal -0.5 1.3","wait 1.35","axis Vertical 0.6 8","axis Horizontal 0.25 2.5","wait 7.5"]
        if k=="C": L+=["axis Vertical 0.7 10","axis Horizontal 0.6 1.8","wait 1.9","axis Horizontal -0.4 2","wait 6.5"]
        L+=["release all","shot tr"+k,"get %s._timer.Status"%M,"wait 0.4"]
    n=["trA","trB","trC"]; out="tagsrec"
else:
    h=sys.argv[2]
    L=["setting views.lines.behind "+h,"set %s._extraCfg.Value pb,last,best"%M,"select "+S,"restart "+S,"waitidle 20","wait 1.6",P+"Li Lines","shot t0","axis Vertical 0.6 4","wait 1.6","shot t1","wait 1.2","shot t2","wait 0.3","release all",
     "restart "+S,"waitidle 20","wait 1.2","tp 638 95.3 -680 90","wait 1.5","shot t3","tp 662 95.3 -675 270","wait 1.2","shot t4","tp 650 95.3 -655 180","wait 1.2","shot t5"]
    n=["t0","t1","t2","t3","t4","t5"]; out="tags_"+h
for c,r in b.run("\n".join(L),80):
    t=" ".join(r)
    if "Li " in c or c.startswith("get") or "rror" in t: print(c[-45:],"|",t.split("returned")[-1][:300])
subprocess.run([sys.executable,"img.py","../out/%s.jpg"%out,"960"]+n)
