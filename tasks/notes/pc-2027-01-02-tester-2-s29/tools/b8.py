# the dark spindle in the replay's pictures of l0 to l5, not in the run's: what is it?
g.run("release all","tp 651 96 -673 90","wait 1"); look(V,(666,94.3,-671.7)); g.run("wait 0.3"); r.shot("dk-out")
for w in ("Feather","leaf","Leaf"): show(w,[l.strip()[:150] for l in g.run("find %s"%w,errors_ok=True)[0].lines if "inactive" not in l][:8])
S.show(r,SB); S.view(r,"FirstPerson"); g.run(*S.stand(r,P5[0][1])); r.shot("dk-re"); 
for w in ("Feather","leaf"): show("replay",w,[l.strip()[:150] for l in g.run("find %s"%w,errors_ok=True)[0].lines if "inactive" not in l][:8])
f=str(r.folder/"dk.txt").replace("\\","/"); g.run(P_("Drawn",659,-672,9,f),errors_ok=True); L_=[l.split("|") for l in open(f,encoding="utf-8",errors="replace") if l.count("|")>6]; show("drawn",len(L_),sorted({(l[0],l[1],l[3][:30],l[4],l[5],l[6],l[-1].strip()[:40]) for l in L_ if float(l[5])>94 and "Tree" not in l[1]})[:25]); x.leave(r)
bsheet(["dk-out","dk-re"],"b8",.2)
