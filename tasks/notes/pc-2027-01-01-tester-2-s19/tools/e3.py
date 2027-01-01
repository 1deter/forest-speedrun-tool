g.run("set %s._keptFailed true"%RU_)
if ut("_keptFailed")=="True" and ut("_url.Value")==r.site.url:
    g.run("set %s._token.Value %s"%(RU_,ans["token"]),"set %s._linkNext 0"%RU_); u=time.time()
    while ut("LinkedName")=="" and time.time()-u<20: g.run("wait 0.5")
    m.typed(r,"open settings general"); g.run("wait 0.6"); pic("e3-linked"); show("linked",ut("LinkedName"))
    q=r.mark()
    for n_ in ("Problem reports","Test versions","Use 4 processor cores","No freeze when closing the inventory","Check for updates at startup"):
        i=find("e3f",n_); cx=int(i[0]+1); r.real("click",0.1,737 if i[0]<700 else 1462,int(i[1]+i[3]/2)); g.run("wait 0.4")
        if n_=="Test versions": pic("e3-ticks")
        r.real("click",0.1,737 if i[0]<700 else 1462,int(i[1]+i[3]/2)); g.run("wait 0.4")
    pic("e3-off"); show([l.split("] ",1)[-1][:130] for l in r.said(q).splitlines() if "sendinput" not in l][:24])
    g.run('set %s._token.Value ""'%RU_,'set %s._linked.Value ""'%RU_); show("token empty",ut("_token.Value")=="")
