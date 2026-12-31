D2=drops(N2)[0]; near_(pos(D2)); pic("d2-live")
g.run(*s.STASH); g.run("call %s Inventory.RemoveItem 96 1 true false"%ME_,errors_ok=True); show("clubs in the bag",have(96))
g.run("set %s Transform.position 646.2,93.3,-693.0"%D2,"wait 1.5"); show("club for the start state",pos(D2))
S3="e2e-clubS"
o3=s.film(r,S3,[(1.2,("wait 0.1",),"stand"),(8,("wait 0.1",),"end")],state={"hands":True}); show("film",o3["place"],{k:v["t"] for k,v in o3["at"].items()}); show("clubs now",[(v,k==D2) for k,v in alldrops().items()])
def at_(tag,sid,times,at,eyes=True):
    m=r.mark(); s.show(r,sid)
    for t in times:
        if eyes: s.view(r,"FirstPerson"); g.run(*s.stand(r,t)); pic("%s-eyes-%g"%(tag,t))
    s.view(r,"Free")
    for t in times: g.run(*s.stand(r,t)); over_(at,1.8,1.8,45); pic("%s-free-%g"%(tag,t))
    x.leave(r); show("LOG",*["\n  "+l for l in seen(m)])
CL=pos(list(alldrops())[0]) if alldrops() else (646.2,93,-693); show("club at",CL)
at_("s3a",S3,(o3["at"]["stand"]["t"],6.0),CL)
near_(CL); pic("s3a-after")
