# step 8 as on a start without network: the list never read
r.site.down=True; CM=g.mod("community"); q=g.run("set %s %s._webLoaded false"%(e2e.PLUGIN,CM),"call %s %s.WebSpots.Clear"%(e2e.PLUGIN,CM),"call %s %s.WebInvalidate"%(e2e.PLUGIN,CM),errors_ok=True); show([a.error for a in q])
L.open_line(r); L.put(r,"downloadspot "); g.run("wait 2"); show("down",L.state(r),L.rows(r)[:3]); r.shot("k4"); L.close(r); r.site.down=False
