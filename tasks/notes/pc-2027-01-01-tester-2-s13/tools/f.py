t0=time.time(); mk=r.mark(); n=w17.NAMES[w17.LONG]; CF_=lambda: (p.field(r,"_filter"),p.field(r,"_finding"))
def see(tag,name):
    onpage(tag); show(tag,"Find now",CF_(),"row in view",[tuple(round(v) for v in i_) for i_ in [find(tag+"x",name[:20],part=True,last=False)] if i_]); pic(tag)
def field(tag):
    f=find(tag,"Find") or find(tag+"-",("Find or create")) or (find(tag+"=",p.field(r,"_filter")) if p.field(r,"_filter") else None)
    r.real("click",0.1,int(f[0]+5),int(f[1]+f[3]/2)); g.run("wait 0.4")
def typ(codes):
    for c in codes: K(c,0.2)
FIL=("21","17","26"); XX=("2d","2d","2d")
see_=see
def see(tag,name): see_(tag.replace(" ","_"),name)
def clear(tag):
    if p.field(r,"_filter"): field(tag); [K("0e",0.06) for _ in range(len(p.field(r,"_filter"))+1)]; K("1c",0.4)
    show(tag,"cleared",CF_())
