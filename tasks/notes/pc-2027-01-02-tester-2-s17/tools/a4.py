R30=r.shared("30_plants_trees"); FERN=(436.77,72.6,90.1)
def fcut(kind,word,at0,hit):
    """the plant cut by the game's own hit, pictures right after it"""
    def act(r,out):
        g.run("tp %.2f %.2f %.2f 270"%(at0[0]+5,at0[1]+2,at0[2]),"wait 4"); f=S.nearest(r,kind,12,word)
        if not f: show("none of",word); return
        at=f[0][1]; g.run(*S.before_it(at,3.2,15),"wait 2"); f=S.nearest(r,kind,12,word); S.moment(r,out,word+"-stands")
        g.run("call %s %s"%(f[0][0],hit),errors_ok=True); S.moment(r,out,word+"-c0"); g.run("wait 0.15"); S.moment(r,out,word+"-c1"); g.run("wait 0.4"); S.moment(r,out,word+"-c2"); g.run("wait 1.5"); S.moment(r,out,word+"-c3")
        show(word,"left",[q for q in S.nearest(r,kind,12,word) if e2e.dist(q[1],at)<0.5])
    return act
r.step="fc"; mk=r.mark()
o=S.film(r,"tst-fern-cut",[(1.5,fcut("CutBush2","fern",FERN,"CutBush2.Hit 8"),None),(0,("wait 0.5",),"end")],state={"hands":True})
show({k:round(v["t"],2) for k,v in o["at"].items()}); mk=S.show(r,"tst-fern-cut"); show("start",R30.begun(r,mk))
S.beside(r,o,["fern-stands","fern-c0","fern-c1","fern-c2","fern-c3"],"fern"); S.over(r,mk); show(errs(mk)); show([l[-260:] for l in r.said(0).splitlines() if "Replay parts: watching" in l][-1:])
