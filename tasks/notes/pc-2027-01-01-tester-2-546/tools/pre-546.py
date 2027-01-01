Zs=("Meds","Coins","Coins (1)")
def one_there(zone,i):
    h=dict((n,h) for n,h,_ in camp("Coins|Meds"))["Greeble_"+zone]; return vals("get %s GreebleZone.instances[%d].gameObject.activeInHierarchy"%(h,i),"get %s GreebleZone.instances[%d].transform.position"%(h,i))
def R(tag):
    o={}
    for n,h,p in camp("Coins|Meds"):
        c=int(vals("get %s GreebleZone.InstanceCount"%h)[0] or 0); o[n.replace("Greeble_","")]="".join("1" if a=="True" else "0" for a in vals(*["get %s GreebleZone.instances[%d].gameObject.activeInHierarchy"%(h,j) for j in range(c)]))+" "+h
    show("  ",tag,o); return {k:v.split()[0] for k,v in o.items()}
def take(zone,i):
    a=one_there(zone,i)
    if a[0]!="True": show("  ",zone,i,"is not there",a[0][:40]); return False
    p=e2e.parse_vec(a[1])
    for back,tilt in ((1.3,62),(1.6,55),(1.0,70),(1.3,50)):
        g.run("tp %.2f %.2f %.2f 270"%(p[0]+back,p[1]+2.4,p[2]),"wait 1",*s.tilt(tilt)); g.run("wait 0.3","press Take","wait 0.6")
        if one_there(zone,i)[0]!="True": show("   took",zone,i); return True
    show("   NOT TAKEN",zone,i); return False
def cz(m): return [l.split("] ",1)[-1][:200] for l in r.said(m).splitlines() if "amp zones" in l or "as they came in again" in l or "put back as they were" in l]
def times(m): return re.findall(r"(?:serialized in|done in) \d+ ?ms[^|,;]{0,30}",r.said(m))
def cmp(a,b_,what): show("  =>","PASS" if a==b_ and a else "DIFFERS",what)
def capt(n,w=5):
    m=r.mark(); q=g.run("capture "+n,"wait %g"%w,timeout=120,errors_ok=True); show("capture",n,[z.error for z in q if z.error],cz(m),times(m),errs(m)); return m
def rest(n,w=5,mode=""):
    m=r.mark(); q=g.run(("restore %s %s"%(n,mode)).strip(),"wait %g"%w,timeout=240,errors_ok=True); show("restore",n,mode,[z.error for z in q if z.error],cz(m),times(m),errs(m)); return m
def go(w=4): g.run("release all","tp %.2f %.2f %.2f 270"%BY,"wait %g"%w)
_R=R
def R(tag):
    for k in range(3):   # the bridge forgets every handle at 20000 listed things: once more
        try: return _R(tag)
        except ValueError: pass
    return _R(tag)
