AT=(545.0,55.0,-13.0); WS=[(518,55,-6),(521,55,-21),(526,55,4)]
aw=[]
def prep(r):
    R_={m_.group(2):m_.group(1) for l in g.run("type mutantFollowerFunctions all max=40")[0].lines if "inactive" not in l for m_ in [re.match(r"\s*(#-?\d+)\s+(\S+)",l)] if m_}
    aw[:]=[e for e in enemies(5000) if e[1] in R_ and e2e.dist(e[2],AT)>90 and "creepy" not in e[1]][:3]
    g.run("tp 545 56 -13 270","wait 1",*S.tilt(8)); show("   before",[q_[1] for q_ in quick(enemies(60))])
    return ["tp 545 55 -13 270"]+["set %s Transform.position %.1f,%.1f,%.1f"%((R_[e[1]],)+q) for e,q in zip(aw,WS)]+["wait 0.3"]+[l for e in aw for l in ("get %s Transform.eulerAngles"%e[0],"get %s Transform.position"%e[0])]
for z in range(3):
    g.run("release all","select "+SID,"restart "+SID,timeout=300); r.until("wait",lambda: f.holding(g),60); g.run("axis Vertical -1 0.02","wait 0.1")
    C5.make_state(r,SC,AT,prepare=prep,narrow=True); pic("k-captured"); z=sum(s_ for p_,t_,s_ in filed(SC)); show("asleep in the file",z,"awake",[(p_,t_) for p_,t_,s_ in filed(SC) if not s_])
    if z>=2: break
g.run("restore %s-src load"%SC,timeout=300); g.run("wait 1"); wt(SC,"k1-full")
