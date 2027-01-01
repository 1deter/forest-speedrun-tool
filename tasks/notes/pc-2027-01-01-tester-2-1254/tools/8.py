f=r.shared("replays").first(r)
def restart(tag,pre=(),pics=False):
    mk=r.mark(); g.run("release all",*pre,timeout=60); g.run("restart "+SID,timeout=300); r.until("wait",lambda: f.holding(g),60); g.run("wait 5")
    q=[(n.split("_")[1][:3],read(h)) for h,n,p in enemies(60)]; ok=sum(v["vis"][:4]=="True" for n,v in q)
    if pics or ok<5: pic(tag)
    a=r.said(mk); ms=re.findall(r"in place: done in (\d+) ms",a)
    g.run("axis Vertical -1 0.3","wait 5.5"); b_=re.findall(r"\d+ of \d+ asleep.*",r.said(mk))
    show(tag,"ms",ms,"animEnabled in the wait",ok,"of",len(q),[(n,v["base"][4:9],v["rand"],v["vis"][:5]) for n,v in q if v["vis"][:4]!="True"],b_[:1])
