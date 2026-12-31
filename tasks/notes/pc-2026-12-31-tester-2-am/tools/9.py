T=s.known(r,"e2e-tam-cave")["at"]["inside-later"]["t"]; D="get %s Instance.TimeOfDay"%ATM; C="get static:UnityEngine.Time realtimeSinceStartup"
num=lambda c: float(s.value(c).split()[0])
for how,jump in (("ESC 1.5 s after a cave jump",T),("ESC on the surface, for comparison",3.0)):
    s.view if 0 else None
    q=g.run(D,C); s.show(r,"e2e-tam-cave"); p=g.run(D,C); g.run(*s.stand(r,1.5))
    e=g.run("set %s._clock.T %.4f"%(RU,jump),"set %s._camSnap true"%RU,"wait 1.5",D,"call %s %s.ToggleReplayCamera"%(e2e.PLUGIN,g.mod(x.RUN)),D,C,"wait 5",D,C)
    show(how,"| before WATCH",num(q[0]),"| paused replay %.1f s later"%(num(p[1])-num(q[1])),num(p[0]),"| before ESC",num(e[3]),"| next frame",num(e[5]),"| 5 s on",num(e[8]),"rate/s",round((num(e[8])-num(e[5]))/(num(e[9])-num(e[6])),3)); x.leave(r)
out=s.known(r,"e2e-tam-walk"); m=s.show(r,"e2e-tam-walk"); s.view(r,"FirstPerson"); s.played(r,out["at"]["walked"]["t"],3.5); r.shot("sap-played"); x.leave(r); r.unwind()
txt=open(str(e2e.LOG),encoding="utf-8",errors="replace").read().splitlines()
show("log lines",len(txt)); show("far views:",[l[:160] for l in txt if "far views" in l][:6]); show("not found:",[l for l in txt if "not all stands" in l])
bad={}
for l in txt:
    if ("[Error" in l or "Exception" in l or "[Warning" in l) : bad[re.sub(r"[-\d.]+","N",l[:170])]=bad.get(re.sub(r"[-\d.]+","N",l[:170]),0)+1
for k,v in bad.items(): show("  x%d"%v,k)
