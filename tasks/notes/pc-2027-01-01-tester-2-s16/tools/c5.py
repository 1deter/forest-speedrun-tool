t0=time.time()
def tm(k): return re.findall(r"(?:took|done in|in place: done in) \d+ ms|\d+ ms[^|]{0,30}",r.said(k))[-4:]
def out(w=14): g.run("release all","tp 545 56 -13 270","wait %g"%w,errors_ok=True,timeout=100); show("  surface bodies",len(enemies(150)))
def back(tag,rs=False):
    k=r.mark(); g.run("restart "+SV if rs else "restore %s-src"%SV,"wait 3",errors_ok=True,timeout=300); world(tag); kinds(); show("   health",hp(),"log",re.findall(LOGY,r.said(k)),"times",[l[22:190] for l in r.said(k).splitlines() if re.search(r"\d+ ms",l) and "Bridge #" not in l][:5],errs(k)[:3])
out(); back("out and back without a kill")
h=thin(); slay(h); g.run("wait 6"); mk=r.mark(); out(); back("killed, out, Quick load")
h=thin(); slay(h); g.run("wait 6"); out(10); back("killed, out, RESTART",True); show(gerr(mk),round(time.time()-t0))
