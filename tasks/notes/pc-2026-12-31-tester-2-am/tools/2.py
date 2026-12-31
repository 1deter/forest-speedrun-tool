m=r.mark()
def note(r,out):
    w=[(h,p,round(e2e.dist((p[0],0,p[2]),(448.6,0,109.5)))) for h,p in s.nearest(r,"LOD_GroupToggle",450,"Waterfall",most=1000)]
    q=[h for h,p in s.nearest(r,"MeshRenderer",80,"Waterfall_cave  (",most=1500)]
    KEEP.write_text(json.dumps({"w":w,"body":q[0]})); show("waterfalls",w,"body",q); show("live at the plain",falls())
stops=list(f31.STOPS); stops.insert(3,(0,note,None))
x.calm(r)
out=s.film(r,FAR,stops); show({k:v["t"] for k,v in out["at"].items()}); show("back at the start",falls(),d.here(r)); show(errs(m))
