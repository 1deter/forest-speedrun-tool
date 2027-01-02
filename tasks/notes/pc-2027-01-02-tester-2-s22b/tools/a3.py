# T-1255: God mode off, the own body kept inside the shark's copy while the replay plays
C=re.search(r"(#-?\d+) shark_base",[l for l in g.run("inspect %s"%H)[0].lines if "shark_base(Clone)" in l][0]+" ").group(1) if 0 else "#"+re.search(r"#(-?\d+) shark_base\(Clone\)","\n".join(g.run("inspect %s"%H)[0].lines)).group(1)
show([l[:110] for l in g.run("inspect %s"%C)[0].lines][:22]); HP="get player PlayerStats.Health"
g.run("set static:Cheats GodMode false","set player PlayerStats.Health 30","call %s._clock.TogglePause"%RC,errors_ok=True); r.undo("set static:Cheats GodMode true"); rows=[]; n_=0; z=time.time()
while time.time()-z<12:
    a=nums(g.run("get %s Transform.position"%C)[0]); q=g.run("tp %.2f %.2f %.2f 0"%(a[0],a[1],a[2]),"set player PlayerStats.AirBreathing.CurrentLungAir 300","wait 0.05","get %s Transform.position"%C,"get player transform.position",HP,"get %s._clock.T"%RC,errors_ok=True)
    c_,p_=nums(q[3]),nums(q[4]); rows.append((S.number(q[6]),round(sum((u-v)**2 for u,v in zip(c_,p_))**.5,1),round(S.number(q[5]) or -1,1))); n_+=1
    if n_==8: r.shot("in-shark"); 
show(n_,"readings (replay s, metres body to copy, health)",rows[::max(1,n_//12)]); show("min health",min(v[2] for v in rows),"nearest",min(v[1] for v in rows),"replay paused",x.get(r,"_clock.Paused")); S.hold(r)
g.run("tp %.2f %.2f %.2f 0"%tuple(c_),"wait 2"); show("2 s in it, paused",g.run(HP)[0].lines,g.run("get player transform.position")[0].lines)
show([l[:160] for l in r.said(mk).splitlines() if re.search("death|shark|hit|damage",l,re.I)][:8],errs(mk)[:4],"folder",r.folder)
