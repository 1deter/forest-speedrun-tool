import json,os,sqlite3,urllib.request
RU_=e2e.PLUGIN+" "+g.mod("upload"); TI=e2e.PLUGIN+" "+g.mod("runtimer"); ut=lambda f: S.value(g.run("get %s.%s"%(RU_,f),errors_ok=True)[0])
show("mod",RU_,"url local",str(ut("_url.Value")).strip('"')==r.site.url,"token",("empty" if str(ut("_token.Value")).strip('"')=="" else "set"),"linked",ut("_linked.Value"),"sendOn",ut("SendOn"))
g.run("set %s._keptFailed true"%RU_); show("keptFailed",ut("_keptFailed"))
g.run("set %s._runnerName.Value TypedTester"%TI,"set %s._pendingName null"%TI,errors_ok=True); show("typed is ours",g.run("get %s._runnerName.Value"%TI)[0].lines)
def noclip():
    V.page(r,V.WORLD); i=find("c1v","Colliders"); r.real("click",0.1,596,int(i[1]+i[3]/2)); g.run("wait 0.3","tab close","wait 0.4"); K("4a",0.8); q=r.mark(); show("noclip",vg("NoclipOn"),"aim",vg("_aimLabel.text"))
    r.real("click",0.1,960,540); g.run("wait 0.6"); a=vg("_shapesHidden"); pic("c1-noclip"); r.real("click",0.1,960,540,"right"); g.run("wait 0.6")
    show("hidden",a,"->",vg("_shapesHidden"),[l.split("] ",1)[-1][:120] for l in r.said(q).splitlines() if "filter" in l]); K("4a",0.8); g.run("set %s false"%vp("_draw.ShowColliders"))
noclip(); m.typed(r,"open settings general"); g.run("wait 0.5"); pic("c1-none"); show("GENERAL no account",[t for t in texts("c1x")][10:40]); end()
