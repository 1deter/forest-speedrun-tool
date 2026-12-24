from d import *
LK="get camera Transform.eulerAngles"; ns=["j0","j2"]
for d in ("0.6","2.0"):
    n="q3d"+d.replace(".",""); p=log_size()
    t=bridge(["restore q3surf","wait 1"]+IN+["press Take","wait "+d,"player","restore q3cave2","player","wait 1","shot "+n]+["wait 1","player"]*3+[HELD,LK,"axis MouseX 1 0.2","wait .3",LK,"axis Vertical 1 0.4","wait 0.6","player"])
    print("== cave",d,held(t),re.findall(r"eulerAngles = (\([^)]*\))",t),[l for l in t.splitlines() if "error" in l]); print("\n".join(raw(t))); lg(p,r"xception|MoveWatch|ended|areas after"); ns.append(n)
t=bridge(["tp 598.94 69.11 940.89 104","wait 1.5","player"]); print("tp out",raw(t))
sheet(ns,"S3",2,640)
