# step 8 again, asked while down and the answer waited for
r.site.down=True; CM=g.mod("community"); g.run("call %s %s.WebSpots.Clear"%(e2e.PLUGIN,CM),errors_ok=True); mk=r.mark()
g.run("call %s %s.WebInvalidate"%(e2e.PLUGIN,CM)); L.open_line(r); L.put(r,"downloadspot "); o=[]
for k in range(8): o.append((xf.get(r,"community","WebStatus"),xf.get(r,"community","WebBusy"),L.state(r)["right"])); g.run("wait 0.4")
show(*["\n  %s"%(v,) for v in o]); show([l[22:160] for l in r.said(mk).splitlines() if "ebsite" in l]); L.close(r); L.open_line(r); L.put(r,"downloadspot "); g.run("wait 1"); show("opened again",L.state(r)["right"]); L.close(r); r.site.down=False
