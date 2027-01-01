b(S.equip(80),"wait 1.5","get static:TheForest.Utils.LocalPlayer Inventory.RightHand._itemId")
h=[e for e in enemies(40) if "male" in e[1] and "female" not in e[1]][0]; H="get %s EnemyHealth.Health"%h[0]
show(h,g.run(H)[0].lines)
for k in range(4):
    p=[e for e in enemies(40) if e[0]==h[0]]
    if not p: show("gone"); break
    if k==0: g.run(*S.before_it(p[0][2],1.6,5),"wait 0.8")
    r.real("click",0.15,960,540); g.run("wait 0.7"); v=read(h[0]); show(k,g.run(H)[0].lines,v["fsm"],v["sleepBOOL"],v["pos"]); pic("s3b-%d"%k)
g.run("wait 3"); pic("s3b-9"); v=read(h[0]); show(v["fsm"],v["sleepBOOL"],v["pos"])
show([(n[:22],read(a)["fsm"]) for a,n,p in enemies(60)])
