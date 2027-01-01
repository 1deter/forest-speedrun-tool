# the reading again, his health set to 15 before the hit so that the trap kills: a cannibal in a spike wall trap; only its root is ever moved, never the object mutantAI is on
r.step="7"; BB.clean(r); T_={}; RR=r.shared("run_report"); CK=r.shared("05_clock_start")
v3=lambda b_: (S.value(b_) or " ".join(b_.lines)) if not b_.error else "gone"
def ready(r): T_["at"]=up("TrapSpikedWall",636,-711); return M.to_start(r)
def rd(k): a=T_["ai"]; t=T_["root"]; return [S.elapsed(r),"get %s trapTrigger.sprung"%T_["trap"],"get %s Transform.position"%t,"get %s Transform.localPosition"%a,"get %s Transform.position"%T_["hips"],"get %s GameObject.activeInHierarchy"%t,"get %s EnemyHealth.Health"%a,"wait %g"%k]
def rows(q): return [[v3(x) for x in q[i:i+7]] for i in range(0,len(q),8)]
def say(tag,x): show("%-6s t=%s sprung=%s root=%s BASE.local=%s hips=%s active=%s health=%s"%((tag,)+tuple(x)))
def near(tag): show(tag,"hips near:",[l.strip()[:120] for l in g.run("find char_Hips 14 max=6",errors_ok=True)[0].lines],"| mutants:",[l.strip()[:110] for w in ("dead","mutant_male") for l in g.run("find %s 14 max=3"%w,errors_ok=True)[0].lines if "#" in l])
def walk(r,out):
    h,p=BB.of(r,"trapTrigger",*T_["at"],9)[0]; T_["trap"]=h; r.cheats(GodMode=True,NoEnemies=False); g.run(*BB.look_at(p[0],p[2],back=5)); RR.spawn(r,"male",-1)
    end=time.time()+20; ai=[]
    while time.time()<end and not ai: g.run("wait 0.3"); ai=S.nearest(r,"mutantAI",40)[:1]
    a=ai[0][0]; c=lambda l: re.search(r"#-?\d+"," ".join(g.run(l)[0].lines).split("returned")[-1].split("=",1)[-1]).group(0)
    T_.update(ai=a,root=c("get %s Transform.parent"%a),hips=c("call %s Transform.Find char_Hips"%a)); show(T_, "came at",ai[0][1],"root's name",g.get(T_["root"],"GameObject.name"))
    b("set %s EnemyHealth.Health 15"%a,"get %s EnemyHealth.Health"%a); end=time.time()+45; began=time.time(); last=None; moved=0
    while time.time()<end:
        q=rows(g.run(*CK.angry(g),*(rd(0.05)*8),errors_ok=True)[-64:]); hit=[x for x in q if x[1]=="True"]
        if hit: [say("before",x) for x in q if x[1]!="True"][-1:]; say("hit",hit[0]); break
        last=q[-1]
        if time.time()-began>5 and moved<4:
            say("walks",last); moved+=1; began=time.time()-8; g.run("set %s Transform.position %.2f,%.2f,%.2f"%(T_["root"],p[0],p[1]+0.3,p[2]+3),errors_ok=True); show("root moved before the trap",moved)
    out["hit"]=float(hit[0][0].split()[0]) if hit else None
    for n in range(6):
        S.moment(r,out,"hit%d"%n); [say("hit%d"%n,x) for x in rows(g.run(*rd(0.01),errors_ok=True))]; near("hit%d"%n)
        if n>3: g.run("wait 1.5")
out=S.film(r,"e2e-547-trap2",[(1.5,lambda r,out:g.run(*BB.look_at(*T_["at"],back=6)),None),(0,walk,None),(0,("wait 0.3",),"end")],state={"hands":True,"prepare":ready})
show("hit at",out.get("hit"),[(n,round(a["t"],2)) for n,a in out["at"].items()]); mk=S.show(r,"e2e-547-trap2"); N=["hit%d"%i for i in range(6)]
S.beside(r,out,N,"where the victim hangs",crop=None)
for n in N: g.run(*S.stand(r,out["at"][n]["t"])); show("replay",n,[l.strip()[:150] for l in g.run("find ForestOverlay_Actor 300 max=4",errors_ok=True)[0].lines])
S.over(r,mk); r.cheats(GodMode=True,NoEnemies=True)
