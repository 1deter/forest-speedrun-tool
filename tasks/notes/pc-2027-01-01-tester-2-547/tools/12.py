# as a runner meets it: a spot whose start has an unlit fire; attempt 1 lights it, RESTART, attempt 2 (the faster one) is watched. The fire is in the picture this time
r.step="12"; BB.clean(r); A=(625.0,-702.0); SID="e2e-547-flames5"; FP=(A[0],-704.1)
FL="Fire_|Flame|Smoke"
def flames(p): return sorted(l[3][:16]+" "+l[-1].strip()[:20] for l in (q.split("|") for q in open(str(p),encoding="utf-8")) if len(l)>8 and re.search(FL,l[3]))
def see(n):
    def act(r,out):
        S.moment(r,out,n); to=r.folder/("run5-%s.txt"%n); q=g.run(S.elapsed(r),BB.probe("Drawn",*A,12,to)); out.setdefault("lists",{})[n]={"t":S.number(q[0]),"at":A+(12,)}; show("run",n,flames(to))
    return act
def ready(r): BB.must(r,"Fire",*A); return M.to_start(r)
look=lambda r,out:g.run(*BB.look_at(*FP,back=2.2),*S.tilt(35),"wait 0.8")
light=lambda r,out:(BB.light(r,*A),g.run("wait 1.5"))
S.film(r,SID,[(1.5,look,None),(0,light,None),(0,see("a1"),None),(0,("wait 9",),None)],state={"hands":True,"prepare":ready})
S.note(r,SID).unlink()
out=S.film(r,SID,[(1.5,look,None),(0,see("u1"),None),(0,light,None),(0,see("lit"),None)],state={"hands":True,"prepare":ready})
show("runs",len(S.lib(r).files(r).runs(SID)),{k:round(v["t"],2) for k,v in out["at"].items()})
mk=S.show(r,SID); S.view(r,"FirstPerson")
for n in ("u1","lit"):
    L_=out["lists"][n]; to=r.folder/("rep5-%s.txt"%n); g.run(*S.stand(r,L_["t"]),BB.probe("Drawn",*L_["at"],to)); show("replay",n,flames(to))
S.beside(r,out,("u1","lit"),"not lit yet, then lit",tag="w5"); S.over(r,mk)
show([l[-170:] for l in r.said(mk).splitlines() if re.search("fire|flame",l,re.I) and "Bridge" not in l][:6])
