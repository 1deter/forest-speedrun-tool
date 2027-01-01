# T-2152 the log cabin: put up, finished where it lies, hit, repaired
r.step="5a-6"; BB.clean(r); at=[None]; M.REPAIRS=(("BuildingHealth","Repair"),)
def ready(r):
    at[0]=up("LogCabin",618,-720)
    if not at[0]: r.stop("no cabin")
    return M.to_start(r)
def go(r,out):
    M.mend(at[0],"cabin")(r,out); show("health",[g.run("get %s BuildingHealth.Hp"%x[0],errors_ok=True)[0].lines[:1] for x in BB.of(r,"BuildingHealth",*at[0],9)])
out=S.film(r,"e2e-5b-cabin2",[(1.5,go,None),(0,("wait 0.5",),"end")],state={"hands":True,"prepare":ready}); show(out.get("did"))
mk=S.show(r,"e2e-5b-cabin2"); n=("cabin-whole","cabin-hurt","cabin-repaired"); show("changed by the hit",BB.changed(r,n[0],n[1]),"by the repair",BB.changed(r,n[1],n[2]))
BB.same(r,out,n,"the cabin whole, hit, repaired"); BB.never_missing(r,out,"cabin-repair","the cabin repaired"); S.beside(r,out,n,"the cabin: none of its logs missing",crop=None); S.over(r,mk)
