def drawn():
    o=[]
    for l in g.run("type SkinnedMeshRenderer 60 max=150",errors_ok=True)[0].lines:
        k=re.search(r"#-?\d+",l)
        if k and "mutant" in l.lower():
            q=g.run("get %s SkinnedMeshRenderer.enabled"%k.group(0),"get %s SkinnedMeshRenderer.isVisible"%k.group(0),errors_ok=True); o.append(l.strip()[:130]+" on,visible="+",".join((z.lines or [str(z.error)])[0].split("=")[-1].split("(")[0].strip() for z in q))
    return [q for q in o if "on,visible=True" in q]
def late(tag,wait,hp=None):
    h=placed(); m=r.mark(); pretype("e2e-fireA"); t0=time.time()
    g.run(*(["set %s EnemyHealth.Health %d"%(h,hp)] if hp else []),"set %s EnemyHealth.douseMult 2"%h,"call %s EnemyHealth.Burn"%h,"wait %.1f"%wait,"call %s %s.Enter false"%(e2e.PLUGIN,LINE)); r.until("replay on",lambda:x.on(r),30); t1=time.time(); show(tag,"WATCH on",round(t1-t0,1))
    for w in (1.5,4,6.5):
        while time.time()-t1<w: time.sleep(.03)
        pic("%s-%g"%(tag,w)); show(w,x.get(r,"_clock.T"),*["\n   "+q for q in drawn()])
    x.leave(r); show("frozen/hidden",[l for l in bad(m) if "live enem" in l])
late("bE",1.6); late("bF",1.6,40)
