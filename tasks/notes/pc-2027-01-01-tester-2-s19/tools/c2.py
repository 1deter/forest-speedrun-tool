import json,os,sqlite3,urllib.request
RU_=e2e.PLUGIN+" "+g.mod("upload"); TI=e2e.PLUGIN+" "+g.mod("runtimer"); ut=lambda f: str(S.value(g.run("get %s.%s"%(RU_,f),errors_ok=True)[0])).strip('"')
DBF=os.path.join(r.site.data,"forest.db"); show("db",os.path.exists(DBF)); RID="r-"+os.urandom(8).hex()
def db(sql,*a):
    c=sqlite3.connect(DBF,timeout=10)
    try:
        with c: return c.execute(sql,a).rowcount
    finally: c.close()
up_=lambda q:[l.split("] ",1)[-1][:150] for l in r.said(q).splitlines() if "Upload:" in l]
def gen(n): m.typed(r,"open settings general"); g.run("wait 0.6"); pic(n); t=texts(n+"x"); i=t.index("RUNNER"); show(n,t[i:i+9])
ans=json.loads(urllib.request.urlopen(urllib.request.Request(r.site.base+"/api/register",data=json.dumps({"runner":RID,"name":"TypedTester"}).encode(),headers={"Content-Type":"application/json"},method="POST"),timeout=15).read()); show("registered","token" in ans)
show("keptFailed",ut("_keptFailed"),"url local",ut("_url.Value")==r.site.url)
if ut("_keptFailed")=="True" and ut("_url.Value")==r.site.url:
    q=r.mark(); g.run("set %s._token.Value %s"%(RU_,ans["token"])); show("account",ut("HasAccount")); gen("c2-account"); g.run("wait 1.5"); show("linked '%s'"%ut("LinkedName"),up_(q),[a for a in r.site.asked if "runner" in a][-3:])
    show("row",db("INSERT INTO src_links (runner_id,src_id,src_name,linked) VALUES (?,?,?,datetime('now'))",RID,"madeup01","MadeUpRunner")); u=time.time()
    while ut("LinkedName")=="" and time.time()-u<66: g.run("wait 1")
    show("linked '%s' after %.0f s with the page open"%(ut("LinkedName"),time.time()-u)); pic("c2-linked"); t=texts("c2lx"); i=t.index("RUNNER"); show(t[i:i+9],up_(q)); show([a for a in r.site.asked if "runner" in a][-3:])
end()
