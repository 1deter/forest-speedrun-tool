exec(open(str(e2e.ROOT/"tasks/notes/pc-2027-01-02-tester-2-s25/tools/c0.py"),encoding="utf-8").read(),globals())
# T-2891 step 3: a run begun far off, then into the middle of what stands there; one broken 30 m away
SWW="static:ForestOverlay.Game.SceneWatch"; B3={}
def things():
    n=int(S.number(g.run("get %s Things.Count"%SWW)[0]) or 0); o=[]
    for i in range(n):
        q=[(a.error or " ".join(a.lines).split("=",1)[-1]).strip() for a in g.run("get %s Things[%d].Root"%(SWW,i),"get %s Things[%d].P"%(SWW,i),errors_ok=True)]; o.append(q)
    return o
def base(r_,out):
    B3["far"]=(me(),[S.value(a) for a in g.run("get %s Things.Count"%SWW,"get %s _knownReach"%SWW)]); g.run("tp 642 61 402.7 90","wait 4"); B3["there"]=(me(),[S.value(a) for a in g.run("get %s Things.Count"%SWW,"get %s _knownReach"%SWW)]); B3["things"]=things(); S.moment(r,out,"base")
OO=S.film(r,"e2e-s29-base",[(1.0,base,None),(0,("wait 1",),"end")],state={"hands":True})
show(B3["far"],B3["there"]); [show(q) for q in B3["things"]]
