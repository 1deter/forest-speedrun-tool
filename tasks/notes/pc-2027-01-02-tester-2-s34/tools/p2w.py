S.show(r,A2); b.same(r,OB,["held1","stood","held2","end1"],"from the hands",base=None); ps=[]
for n in TB: g.run(*S.stand(r,TB[n])); r.shot("h-"+n); ps+=["run-"+n,"h-"+n]
S.view(r,"Free"); PL="call %s._replayCam.Place"%RC
for n in TB: g.run(*S.stand(r,TB[n])); g.run("%s %.1f,%.1f,%.1f %d %d"%(PL,666,97.5,-723,18,0),"wait 0.4",errors_ok=True); r.shot("hf-"+n); ps.append("hf-"+n)
grid("p2",ps,box=(.1,.1,.9,.95)); show([l[21:330] for l in r.said(MK2).splitlines() if re.search(r"Replay buildings|einforcement",l)][-8:],errs(MK2)[:5]); x.leave(r)
