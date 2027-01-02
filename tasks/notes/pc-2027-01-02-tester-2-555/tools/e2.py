g.run("restart "+CUT,"wait 3",timeout=200); y0=x.here(r); show("holding",F.holding(g),"at",y0)
mk=S.show(r,CUT); RC=S.runner(r); NM=[k for k in ("tree-stands","tree-falls","tree-down","fern-stands","fern-later") if k in o["at"]]
for n in NM: g.run(*S.stand(r,o["at"][n]["t"])); g.run("wait 2"); r.shot("rp-"+n)
g.run(*S.stand(r,o["at"]["tree-stands"]["t"])); g.run("wait 2"); r.shot("rp-back")
g.run(*S.stand(r,o["at"]["tree-down"]["t"])); g.run("wait 2"); r.shot("rp-again"); S.view(r,"Free"); g.run("wait 1"); r.shot("rp-free"); S.view(r,"FirstPerson")
x.leave(r); show("ESC: from his place",round(x.flat(y0,x.here(r)),2),errs(mk),[l[-150:] for l in r.said(mk).splitlines() if "far views" in l])
W,H=470,264; s_=Image.new("RGB",(W*len(NM),H*3))
for i,n in enumerate(NM):
    for k,f_ in enumerate(("run-"+n,"rp-"+n)): s_.paste(Image.open(r.folder/(f_+".png")).convert("RGB").resize((W,H)),(i*W,k*H))
for i,n in enumerate(("rp-back","rp-again","rp-free")): s_.paste(Image.open(r.folder/(n+".png")).convert("RGB").resize((W,H)),(i*W,2*H))
s_.save(r.folder.parent/"hands"/"e2.jpg",quality=82)
