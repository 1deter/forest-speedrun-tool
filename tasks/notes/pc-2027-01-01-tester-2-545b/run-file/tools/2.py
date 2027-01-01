L.open_line(r); L.put(r,"bind "); show("free keys",L.rows(r,60)); show(L.state(r)); L.close(r)
for a in ("open edit hud","goto","watch","noclip","help"):
    L.open_line(r); L.put(r,a); q=L.state(r); show(a,{k:q[k] for k in ("faults","runs","hint","rows","said")},L.rows(r,6)); L.close(r)
