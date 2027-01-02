def cop():
    o=[]
    for l in g.run("find ForestOverlay_Actor_animal",errors_ok=True)[0].lines:
        h=re.match(r"\s*(#-?\d+)",l)
        if h and "[inactive]" not in l: o.append((h.group(1),re.search(r"animal:([\w ]+)",l).group(1),S.PLACE.search(l).groups() if S.PLACE.search(l) else None))
    return o
# the landing in the replay: paused at each picture's time, then played across it at 1x; the grass stays off
S.show(r,SB); S.view(r,"FirstPerson"); g.run("set %s 0"%TE); RC=S.runner(r); T=LA["try"][-1]; P5=[q for q in T["pics"] if q[0]!="seen"]
def bird_at(p):
    c=[]
    for h,k,_ in cop():
        if "lb_" not in k: continue
        kid=[re.search(r"#-?\d+",l).group(0) for l in g.run("inspect %s"%h)[0].lines if re.search(r"#-?\d+ \w*lb_",l) and "Overlay" not in l][:1]; q=pl(kid[0] if kid else h); c.append((round(math.dist(q,p),2),k.strip(),[round(v,2) for v in q],kid[0] if kid else h))
    return sorted(c)[:2]
for n,t,t2,v in P5:
    g.run(*S.stand(r,t)); r.shot("re-"+n); show(n,t,"run, read at",t2,[round(z,2) for z in v[4]],"replay",bird_at(v[4]))
h_=bird_at(P5[0][3][4])[0][3]; g.run(*S.stand(r,P5[0][1]-1.5)); g.run("call %s._clock.TogglePause"%RC); o=[]; e_=time.time()+9
while time.time()<e_:
    q=g.run(*(["get %s._clock.T"%RC,"get %s Transform.position"%h_,"wait 0.1"]*10),errors_ok=True); o+=[(round(S.number(q[i]) or 0,2),[round(z,2) for z in nums(q[i+1])]) for i in range(0,30,3)]
S.hold(r); show("played",o[::5]); x.leave(r)
bsheet([a+n for n in("l0","l2","l5","l6") for a in("run-","re-")],"b6",.16)
