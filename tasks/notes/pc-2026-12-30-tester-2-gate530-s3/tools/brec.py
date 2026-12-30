"""the book run: links resting and passing, pages, stats, to-do with a tick, map"""
import json, lib as L
def snap(mod,r,out,name):
    a=mod.clock(r); L.pic("live-"+name); z=mod.clock(r); out["at"][name]={"t":a,"z":z}
def act(mod,pages):
    def bk(r,out):
        g=r.g; g.run("call %s Create.OpenBook"%mod.ME,"wait 2.5"); l=mod.links(r)
        ix=[q for q in l if q[1]=="Index"]
        if ix: g.run("call %s SelectPageNumber.OnClick"%ix[0][0],"wait 1.5"); l=mod.links(r)
        snap(mod,r,out,"b0-open"); pad=mod.pace(r)
        row=lambda n:[q for q in l if q[1]==n and q[2] and q[2][1]<800][0]
        def over(spot,name,rest=0.8,sec=0.8):
            mod.glide(r,spot,seconds=sec,pad=pad); g.run("wait %.1f"%rest); snap(mod,r,out,name)
        rows=sorted([q for q in l if q[2] and q[2][1]<800],key=lambda q:q[2])
        f=row("6 0 Build_Furniture1"); oth=[q for q in rows if q[1]!=f[1]]; a,b_=oth[len(oth)//4],oth[3*len(oth)//4]
        over(a[2],"i1-other"); over(f[2],"i2-furniture"); over(b_[2],"i3-other2"); over((1100.0,500.0),"i4-away")
        out["rows"]=[a[1],f[1],b_[1]]
        out["at"]["pass0"]={"t":mod.clock(r)}
        for q in rows[::2]: mod.glide(r,q[2],seconds=0.35,pad=pad)
        mod.glide(r,(1100.0,500.0),seconds=0.3,pad=pad); out["at"]["pass1"]={"t":mod.clock(r)}
        mod.glide(r,f[2],seconds=0.5,pad=pad); g.run("wait 0.4","call %s SelectPageNumber.OnClick"%f[0],"wait 0.3"); snap(mod,r,out,"p0-turned"); g.run("wait 1.2")
        import lk; k=lk.K(r,mod.side(r),None); u=k.up(k.h(k.v("get %s SelectPageNumber.MyPageNew"%f[0])[0])); page=u[0][0]
        pl=[]
        for z in k.tree(page,1)[1:]:
            c=k.v("get %s GameObject.name"%z)[0]
            if "GuiBuild" in c or "Gui" in c:
                q=mod.triple(g.run("get %s Renderer.bounds.center"%z,errors_ok=True)[0]); sp=mod.seen_at(r,mod.ME+" MainCam.",[q])[0]
                if sp: pl.append((c,sp))
        pl.sort(key=lambda q:"WorkBench" not in q[0]); out["plans"]=pl
        for i,(n,sp) in enumerate(pl[:3]): over(sp,"f%d-plan"%(i+1))
        over((1100.0,300.0),"f4-away"); l=mod.links(r)
        for name,tick,page_ in pages:
            t=[q for q in l if q[1]==page_]
            if not t: out.setdefault("no",[]).append(page_); continue
            g.run("call %s SelectPageNumber.OnClick"%t[0][0],"wait 0.3"); snap(mod,r,out,name+"a"); g.run("wait 1"); 
            if tick: g.run(*tick); g.run("wait 0.6")
            snap(mod,r,out,name+"b"); l=mod.links(r) or l
        g.run("call %s Create.CloseTheBook false"%mod.ME,"wait 1.5"); snap(mod,r,out,"z-shut")
    return bk
