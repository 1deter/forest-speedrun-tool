def nb(tag):
    o=[]
    for h,n in zn(75,"")[:9]:
        c=vals("get %s GreebleZone.InstanceCount"%h,"get %s GreebleZone.currentlyVisible"%h,"get %s GreebleZone.MpSync"%h); k=min(int(c[0]) if c[0].isdigit() else 0,12)
        i=vals(*["get %s GreebleZone.instances[%d]"%(h,j) for j in range(k)]) if k else []; o.append("%s %s/%s vis %s sync %s"%(n.split("_")[-1],sum(not("ERR" in a or a in("null","None")) for a in i),c[0],c[1][0],c[2][0]))
    show("   ",tag,"; ".join(o))
def ld(): 
    t=time.time(); q=g.run("restore e2e-tap-q1",timeout=120)[0]; show("  loaded, %.1f s"%(time.time()-t),q.error or "")
nb("before, gone"); ld(); time.sleep(1); ld(); time.sleep(2.5); rd("two loads 1 s apart"); nb("after")
time.sleep(17); ld(); time.sleep(2.5); rd("20 s later"); nb("after")
time.sleep(17); ld(); time.sleep(2.5); rd("20 s later again"); nb("after")
