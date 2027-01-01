show([l[22:260] for l in r.said(0).splitlines() if "vs Last" in l or "vs last" in l.lower()][-3:]); g.run("release all","tab close")
p.show(r,six.FIVE); show("filter",p.field(r,"_filter"),p.field(r,"_finding"))
r.restart_game(); show("title again")
