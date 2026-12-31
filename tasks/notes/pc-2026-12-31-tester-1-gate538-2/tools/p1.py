def fps(sec=5):
    a=g.run("call "+s.SPIKES.split("call ")[1],"get static:UnityEngine.Time frameCount","get static:UnityEngine.Time realtimeSinceStartup","wait %g"%sec,"get static:UnityEngine.Time frameCount","get static:UnityEngine.Time realtimeSinceStartup",timeout=60)
    v=[s.number(a[i]) for i in(1,2,4,5)]; return "%.0f fps, longest %s ms"%((v[2]-v[0])/(v[3]-v[1]),s.longest(r))
C0=(P1[0]-5,P1[1],P1[2])
def lying(): return [k for k,v in roots().items() if "_Dummy(Clone)" in v or "RAGDOLL" in v]
def perf(tag):
    n=len(lying()); g.run("tp %.2f %.2f %.2f 270"%(P1[0]+3,P1[1]+.2,P1[2]),"wait 0.4",*s.tilt(20)); g.run("wait 0.5"); live=fps(4); x.watch(r,W); s.view(r,"Free"); over_(C0,3,8,25); rep_=fps(5); T=x.get(r,"_clock.T"); pic(tag+"-perf-in"); x.leave(r); g.run("wait 1"); show(tag,"bodies",n,"| live",live,"| in the replay",rep_,"T",T,"| live again",fps(4)); pic(tag+"-perf-live")
perf("n2")
