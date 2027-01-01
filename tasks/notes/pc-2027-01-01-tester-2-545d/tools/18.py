import json
aid="a-b0268c0ba91ccb1d"; rr=r.shared("run_report"); c,t=r.site.http("GET","/api/attempts/%s/marks"%aid,admin=True); show(c,t[:300]); show([l.split("] ",1)[-1][:200] for l in r.log.since(0).splitlines() if "pload" in l and "Bridge" not in l][-8:])
n=e2e.CONFIG/"runs"/"newgame-zz-two"; show([(p.name,p.stat().st_size) for p in n.glob("*")] if n.exists() else "no runs folder"); b("run status") if 0 else None
c,t=r.site.http("GET","/api/attempts/%s"%aid,admin=True); j=json.loads(t); show({x:(v if not isinstance(v,(list,dict)) else type(v).__name__+str(len(v))) for x,v in j.items()})
