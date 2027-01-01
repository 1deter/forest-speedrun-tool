# T-2858 4: a suitcase opened in a run
r.step="9"; BB.clean(r); sid="e2e-58-case"; A=(955.0,-607.0)
def go(r,o):
    y=float(re.findall(r"-?\d+\.\d+"," ".join(g.run("ground %g %g"%A,errors_ok=True)[0].lines)+" 80.0")[-1])
    g.run("tp %g %g %g 270"%(A[0],95,A[1]),"wait 3"); f=S.nearest(r,"SuitCase",60); show("cases",len(f),f[:3])
    if not f: return
    h,at=f[0]; o["case"]=[h,at]; g.run(*S.before_it(at,2.0,40),"wait 1"); S.moment(r,o,"shut"); o["t0"]=S.number(g.run(S.elapsed(r))[0]); g.run("call %s SuitCase.Open_Perform"%h,"wait 1.5",errors_ok=True); S.moment(r,o,"open")
S.film(r,sid,[(1.5,go,None),(0,("wait 0.5",),None)],state={"hands":True})
o=S.known(r,sid); show(o.get("case"),o.get("t0"),[l[:150] for q in pair(sid,"SuitCase") for l in [q[0]]+q[1]][:10])
if "open" in o["at"]:
    mk=S.show(r,sid); S.beside(r,o,("shut","open"),"shut, then open",tag="w9"); S.over(r,mk)
