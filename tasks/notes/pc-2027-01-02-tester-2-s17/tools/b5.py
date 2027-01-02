h="#798680"; show([(q.cmd,(" ".join(q.lines) if not q.error else q.error)[:260]) for q in g.run("get %s GameObject.name"%h,"get %s PickUp._itemId"%h,"get %s PickUp._destroyTarget"%h,"get %s PickUp.enabled"%h,"get #254932 position","get #254932 localScale","get %s position"%h,errors_ok=True)])
q=g.run("inspect #254932","inspect %s"%h,errors_ok=True); show([(z.error or " | ".join(z.lines))[:1500] for z in q])
for l in [z.strip().split()[0] for z in g.run("type LOD_Base 60 max=400",errors_ok=True)[0].lines if "LibertyCap" in z][:2]:
    show([(" ".join(z.lines) if not z.error else z.error)[:150] for z in g.run("get %s transform.position"%l,"get %s transform.localScale"%l,"get %s LOD_Base.enabled"%l,"get %s transform.parent.name"%l,errors_ok=True)])
