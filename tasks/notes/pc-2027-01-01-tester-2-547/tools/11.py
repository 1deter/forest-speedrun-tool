# the run with the wrong flames watched once more, then a fourth run at the plot of the third, whose lit fire was taken away just before
r.step="11"
FL="Fire_|Flame|Smoke"
def flames(p): return sorted(l[3][:16]+"@%.1f,%.1f"%(float(l[4]),float(l[6]))+" "+l[-1].strip()[:20] for l in (q.split("|") for q in open(str(p),encoding="utf-8")) if len(l)>8 and re.search(FL,l[3]))
def quick(tag,sid,names=("u1","u3","lit")):
    o=S.known(r,sid); mk=S.show(r,sid); S.view(r,"FirstPerson")
    for n in names:
        L_=o["lists"][n]; to=r.folder/("%s-%s.txt"%(tag,n)); g.run(*S.stand(r,L_["t"]),BB.probe("Drawn",*L_["at"],to)); show(tag,n,"t=%.2f"%L_["t"],"replay",flames(to))
    S.over(r,mk)
quick("second-again","e2e-547-flames2"); show("lit fire at B before",BB.lit(r,632.0,-702.0)); 
BB.clean(r); A=(632.0,-702.0)
def see(n):
    def act(r,out):
        S.moment(r,out,n); to=r.folder/("run4-%s.txt"%n); q=g.run(S.elapsed(r),BB.probe("Drawn",*A,12,to)); out.setdefault("lists",{})[n]={"t":S.number(q[0]),"at":A+(12,)}; show("run4",n,flames(to))
    return act
def ready(r): BB.must(r,"Fire",*A); return M.to_start(r)
acts=[(1.5,lambda r,out:g.run(*BB.look_at(*A,back=1.6),*S.tilt(45),"wait 0.8"),None),(0,see("u1"),None),(0,("wait 1",),None),(0,see("u3"),None),(0,lambda r,out:(BB.light(r,*A),g.run("wait 1.5")),None),(0,see("lit"),None)]
S.film(r,"e2e-547-flames4",acts,state={"hands":True,"prepare":ready}); quick("fourth","e2e-547-flames4")
