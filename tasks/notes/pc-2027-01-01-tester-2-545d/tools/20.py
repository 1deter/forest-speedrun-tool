import json
aid="a-b0268c0ba91ccb1d"; M=r.shared("run_report").marks(r,aid); show([k for k in M]); show([(x[0],x[1],x[2],round(x[7],1)) for x in M["buildings"]][7:]); j=json.loads(r.site.http("GET","/api/attempts/"+aid,admin=True)[1]); show(j.get("recording"))
k=r.mark(); K("3e",3) if 0 else None
