CNT=lambda: len([1 for _ in (e2e.CONFIG/"segments").rglob("*.txt")]) if (e2e.CONFIG/"segments").is_dir() else None
def stt(): return {"filter":p.field(r,"_filter"),"typing":p.field(r,"_finding"),"sel":sel(),"view":p.field(r,"_view"),"on":p.field(r,"_onId")}
def one(tag,name,part=False,wh="click"):
    """exactly one real click on the text, the state before and after"""
    i=find(tag+"-b",name,part=part,last=False)
    if not i: show(tag,"NOT ON PAGE",name); return
    a=stt(); r.real("click",0.1,int(i[0]+min(i[2]/2,30)),int(i[1]+i[3]/2)); g.run("wait 0.7"); show(tag,"before",a,"after",stt()); pic(tag)
