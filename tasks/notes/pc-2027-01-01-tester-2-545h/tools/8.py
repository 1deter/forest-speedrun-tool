M=r.shared("38_hit_broken"); S=M.side(r); BB=M.built(r); W=M.B; SID="e2e-r38-dock2"
was,r.step=r.step,"38-8"; BB.clean(r)
def hurt(r,out):
    g.run(*BB.look_at(*W,back=10)); BB.seen("dock2-whole",*W,9)(r,out)
    for i in range(3): g.run(BB.ALL.probe("Use",*W,7,r.folder/"dock2-use.log"),"wait 0.7")
    for n,w in (("dock2-1s",0.3),("dock2-3s",2),("dock2-8s",5)): g.run("wait %g"%w); BB.seen(n,*W,9)(r,out)
out=S.film(r,SID,[(1.5,hurt,None),(0,("wait 0.5",),"end")],state={"hands":True,"prepare":M.before(("Dock",W))})
mk=S.show(r,SID); N_=("dock2-whole","dock2-1s","dock2-3s","dock2-8s")
BB.same(r,out,N_,"a dock hit three times, looked at 1, 3 and 8 s later"); S.over(r,mk)
def rot(f): return sorted(tuple(l.split("|")[4:11]) for l in (r.folder/f).read_text().splitlines() if "Log_Main_low" in l)
for n in N_:
    for w in ("run","replay"): show(n,w,rot("%s-%s.txt"%(w,n)))
r.step=was
