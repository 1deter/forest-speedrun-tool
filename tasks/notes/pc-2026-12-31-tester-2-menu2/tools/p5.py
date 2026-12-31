t0=time.time(); c=r.shared("controls")
L.open_line(r); L.put(r,"compare "); r.g.run("wait 0.3")
fr=m.take(r,"cl2",1); at=next(((round(i[0]+i[2]/2),round(i[1]+i[3]/2)) for w,i in names(fr) if "Other A" in w),None)
r.real("click",0.3,at[0],at[1],"left",0.06); r.g.run("wait 0.4"); r.real("key",0.3,"1c",0.05); r.g.run("wait 1")
show("ENTER on Other A: open",L.is_open(r),"compare",C()); pic("cmp-A-run")
L.open_line(r); L.put(r,"compare "); show(L.rows(r)); L.close(r)
def dd(mod,f):
    g=lambda s: r.g.get(e2e.PLUGIN,r.g.mod(mod)+"."+f+s).strip('"')
    return dict(open=g(".IsOpen"),shown=g("._pick.ShownRows"),count=g("._pick.Count"),side=g("._coverSide"))
def clk2(at,wait=0.6): r.real("click",0.3,round(at[0]),round(at[1]),"left",0.06); r.g.run("wait %g"%wait)
def trial(tag,mod,f,where,val,letters):
    at=where(m.take(r,tag+"-0",1))
    if not at: show(tag,"NOT FOUND"); return None
    v0=val(); clk2(at); a=dd(mod,f); pic(tag+"-1")
    r.real("hover",0.2,round(at[0]),round(at[1])+70); r.real("wheel",0.2,2,-120,0.15); r.g.run("wait 0.3"); r.shot(tag+"-w")
    for k in letters: r.real("key",0.1,k,0.05)
    r.g.run("wait 0.4"); bb=dd(mod,f); r.shot(tag+"-2")
    r.real("key",0.2,"01",0.06); r.g.run("wait 0.6"); d=dd(mod,f); r.shot(tag+"-3")
    show(tag,"clicked",a,"typed",bb,"ESC open=",d["open"],"value same",val()==v0,v0,"menu",r.g.get(e2e.PLUGIN,r.g.mod("mainwindow")+".PanelOpen"))
    return at
p.show(r,w17.MINE,p.EDIT)
cm=trial("cmpdd","practicerun","_cmpDd",lambda f:c.mark(f,"Compare to"),C,["18"])
if cm:
    clk2(cm); fr=m.take(r,"cmpdd-open",1); show([n for n in names(fr) if n[1][1]>cm[1]-10][:14])
    at=next(((i[0]+i[2]/2,i[1]+i[3]/2) for w,i in names(fr) if "Other B" in w or "OTHER B" in w),None); show(at)
    if at: clk2(at,1); show("Other B clicked", dd("practicerun","_cmpDd")["open"], C()); pic("cmpdd-B")
show("s",round(time.time()-t0))
