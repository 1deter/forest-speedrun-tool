for k in("newGooseAi","lb_Bird","newGooseAi"): show(k,[l[:120] for l in g.run("type %s all max=6"%k,errors_ok=True)[0].lines])
show([l[:120] for l in g.run("fields static:ForestOverlay.Game.ActorReader Last",errors_ok=True)[0].lines if re.search("oose|eese",l)])
show([l[:140] for l in g.run("type newGooseController all max=6","type gooseController all max=6","types oose",errors_ok=True)[2].lines][:12])
show(me(), g.get(e2e.PLUGIN,"_host.Profile") if 0 else "", g.get("static:ForestOverlay.Core.Practice","Any") if 0 else "")
for h,_ in S.nearest(r,"Fish",900)[:8]:
    show(h,[l[:150] for l in g.run("find %s"%h,"inspect %s"%h,errors_ok=True)[1].lines if "Mesh" in l or "mesh" in l][:3])
