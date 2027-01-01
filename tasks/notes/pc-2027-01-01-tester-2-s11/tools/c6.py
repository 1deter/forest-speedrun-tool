t0=time.time(); mk=r.mark(); n=w17.NAMES[w17.LONG]; CF_=lambda: (p.field(r,"_filter"),p.field(r,"_finding"))
def setfind(tag):
    w17.online(r); g.run("wait 0.3"); f=find(tag+"0","Find") or find(tag+"00",p.field(r,"_filter"))
    if p.field(r,"_filter"): 
        r.real("click",0.2,int(f[0]+5),int(f[1]+10)); g.run("wait 0.3"); [K("0e",0.1) for _ in range(9)]; K("1c",0.4)
    show(tag,"cleared",CF_()); i=find(tag+"a","Aa filler 05") or find(tag+"a2","Aa filler 30"); r.real("click",0.2,int(i[0]+40),int(i[1]+i[3]/2)); g.run("wait 0.8"); onpage("filler picked")
    f=find(tag+"b","Find"); r.real("click",0.2,int(f[0]+20),int(f[1]+f[3]/2)); g.run("wait 0.4")
    for c in ("21","17","26"): K(c,0.25)
    show(tag,"typed",CF_())
def go(tag,keys):
    setfind(tag)
    for k in keys: K(k,0.6)
    show(tag,"closed",CF_()); onpage("before")
    show(L.do(r,"spot "+n,1,2)); show("right after",CF_()); K("3c",1); pic("g"+tag); onpage(tag); show(tag,"END",CF_(),"row",find("g%sx"%tag,n[:20],part=True,last=False)); K("3c",0.5)
go("A",("1c","3c")); show("errs",errs(mk),round(time.time()-t0))
