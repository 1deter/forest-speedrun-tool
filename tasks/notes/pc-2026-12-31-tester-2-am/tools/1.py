b("get %s %s._url.Value"%(e2e.PLUGIN,g.mod("upload")))
v=g.get(e2e.PLUGIN,g.mod("upload")+"._token.Value"); show("site token","empty" if not (v or "").strip('"') else "set")
def bend(tag):
    for h,p in s.nearest(r,"touchBendingCollisionGS",9)[:3]: show(tag,h,p,vals(*["get %s touchBendingCollisionGS.%s"%(h,k) for k in ("intialTouchForce","timer","touched")]))
def walk(r,out):
    bend("before"); a=d.here(r); g.run("axis Vertical 1 0.9","wait 1.0","release all"); show("walked",a,"->",d.here(r)); bend("after")
m=r.mark()
out=s.film(r,"e2e-tam-walk",[(0.6,walk,"walked"),(0,("wait 1",),"later"),(0,("wait 0.3",),"end")],at=(456.7,76.8,109.6))
s.show(r,"e2e-tam-walk"); s.beside(r,out,("walked","later"),"walked in"); x.leave(r); r.unwind(); show(errs(m))
