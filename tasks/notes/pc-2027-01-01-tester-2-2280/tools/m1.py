g.run("set static:Cheats GodMode true","set static:Cheats NoEnemies false","tp 545 56 -13 270","wait 6",errors_ok=True,timeout=60)
AT=(545.0,55.0,-13.0); WS=[(518,55,-6),(521,55,-21),(526,55,4)]; aw=[]
def prep(r):
    R_={m_.group(2):m_.group(1) for l in g.run("type mutantFollowerFunctions all max=40")[0].lines if "inactive" not in l for m_ in [re.match(r"\s*(#-?\d+)\s+(\S+)",l)] if m_}
    aw[:]=[e for e in enemies(5000) if e[1] in R_ and e2e.dist(e[2],AT)>60 and "creepy" not in e[1]][:3]
    show("   homes",[(e[1],[round(c) for c in e[2]],"%.0f m from him"%e2e.dist(e[2],AT)) for e in aw]); g.run("tp 545 56 -13 270","wait 1",*S.tilt(8))
    return ["tp 545 55 -13 270"]+["set %s Transform.position %.1f,%.1f,%.1f"%((R_[e[1]],)+q) for e,q in zip(aw,WS)]+["wait 0.3"]
C5.make_state(r,SN,AT,prepare=prep,narrow=True); pic("captured"); show("file, 60 m round him",[([round(c,1) for c in p_],t_,"asleep" if s_ else "awake") for p_,t_,s_ in filed(SN)])
b("get %s _it"%PH)
