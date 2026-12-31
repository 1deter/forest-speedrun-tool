b("get %s %s._url.Value"%(e2e.PLUGIN,g.mod("upload")))
v=g.get(e2e.PLUGIN,g.mod("upload")+"._token.Value"); show("site token","empty" if not (v or "").strip('"') else "set")
x.calm(r); show("here",d.here(r)); g.run("capture e2e-tap-s0","wait 1",timeout=60); fresh(); x.calm(r)
def pos(): return min(closed(),key=lambda z:e2e.dist(z[1],SP))
def near(r,out):
    p=SP; g.run("tp %.2f %.2f %.2f 270"%(p[0]+5.5,p[1]+2,p[2]),"wait 2"); q=d.here(r); g.run("axis Vertical 0.6 %.2f"%max(0.1,(q[0]-p[0]-2.0)/3.8),"wait 1.2","release all",*s.tilt(40)); show("he",d.here(r),"it",pos())
def op(r,out):
    h,p=pos(); root=parts(h)[1][0]; g.run("call %s SuitCase.Open_Perform"%h,"wait 1.5"); keep(p4r=root,op=p); show("opened",p,parts(root)[0]); r.shot("1-run-open")
    for l in g.run("inspect %s"%root)[0].lines:
        z=re.search(r"(#-?\d+) (SuitCaseSpawnPos)",l)
        if z:
            for n in g.run("inspect %s"%z.group(1))[0].lines[1:]:
                show("  pos:",n.strip()[:110]); k=re.match(r"\s*(#-?\d+)",n)
                if k and "Clone" in n:
                    for n2 in g.run("inspect %s"%k.group(1))[0].lines[1:]: show("     ",n2.strip()[:110])
    show("inside",inside(root)); show(near_items())
def take(k):
    def f(r,out): g.run("press Take","wait 0.9"); r.shot("1-run-%s"%k); show(k,near_items())
    return f
def crate(r,out): g.run("tp 749.4 78.6 614.6 270","wait 1.2",*s.tilt(20)); g.run("wait 1.5")
m=r.mark()
out=s.film(r,"e2e-tap-r1",[(1.5,near,"shut"),(0,op,"open"),(0,take("one"),"one"),(0,take("two"),"two"),(0,take("three"),"three"),(0,crate,"flare"),(0,("wait 1",),"end")])
show({k:round(v["t"],2) for k,v in out["at"].items()}); show(errs(m))
