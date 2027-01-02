# when the copies' flames are there, played over each start, the second lighting and the end
TG="call %s._clock.TogglePause"%RC
def playspan(t0,sec):
    g.run(*S.stand(r,t0)); g.run(TG); o=[]; z=time.time()
    while time.time()-z<sec:
        b_=g.run(*(["get %s._clock.T"%RC,"find AnimalFire1 90","wait 0.03"]*4),errors_ok=True)
        for i in range(0,12,3): o.append((round(S.number(b_[i]),2),any("ForestOverlay_Actor" in l and "[inactive]" not in l for l in b_[i+1].lines)))
    S.hold(r); return o
for tag,t0,sec in (("one starts",1.8,2),("one ends",15.5,4.5),("two starts",20.3,2),("two lit again",25.5,2),("two ends",34.3,4)): show(tag,spans(playspan(t0,sec)))
g.run(*S.stand(r,30.0)); show("paused in two at 30",{k[-30:]:len(v) for k,v in flames().items() if "animal" in k})
i=[Image.open(r.folder/(n+".png")).convert("RGB").crop((int(W_*.38),int(H_*.4),int(W_*.62),int(H_*.85))) for n in ("run-two-burn","fr-two")]
for n_,t in (("fa",24.5),("fb",29.0)): S.played(r,t,1); r.shot(n_); i.append(Image.open(r.folder/(n_+".png")).convert("RGB").crop((int(W_*.38),int(H_*.4),int(W_*.62),int(H_*.85))))
s_=Image.new("RGB",(4*i[0].width,i[0].height)); [s_.paste(v,(k*i[0].width,0)) for k,v in enumerate(i)]; s_.resize((1400,int(1400*s_.height/s_.width))).save("C:/ForestCopies/s22-two.jpg"); s_.resize((1400,int(1400*s_.height/s_.width))).save(r.folder/"two.jpg")
x.leave(r); show("left",[l.strip()[:90] for l in g.run("find AnimalFire1 500",errors_ok=True)[0].lines],[l for l in r.said(mk).splitlines() if "could not be shown" in l],errs(mk)[:4])
