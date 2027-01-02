# birds within 28 m and geese, looked at; then the same played with the game's motion blur on, own hidden birds looked up in the picture
def act_b(r,out):
    for k in range(3): aim("lb_",2,out,"bird%d"%k,28); g.run("wait 2")
def act_g(r,out):
    g.run("tp 642 66 402.7 90","wait 2"); out["geese"]=[(round(v[0]),v[2],tuple(round(c) for c in v[1])) for v in find0("goose",me(),300)][:12]; aim("goose",2,out,"goose",150)
# a take is only counted where the bird is a real one
of=S.film(r,"t1258-near",[(1.5,act_b,None),(0,act_g,None),(0,("wait 0.5",),"end")],state={"hands":True}); show(of.get("aimed"),"geese",of.get("geese")); nn=[n for n in of["at"] if n!="end"]
mk=S.show(r,"t1258-near"); S.view(r,"FirstPerson")
for n in nn: g.run(*S.stand(r,of["at"][n]["t"])); r.shot("rep-"+n)
show(r.shared(P39).copies(r)); pairs=[]
for n in nn:
    for k in ("run-","rep-"): Image.open(r.folder/(k+n+".png")).convert("RGB").crop((760,390,1160,690)).resize((600,450)).save(r.folder/("z"+k+n+".png"))
    pairs+=["zrun-"+n,"zrep-"+n]
if pairs: sheet("near-z",pairs,2,".png")
# blur
b("set %s High"%MB,"get %s"%MB); g.run(*S.stand(r,0.3)); g.run("wait 1","call %s._clock.TogglePause"%RC)
CAMP="BepInEx_Manager"; seen_=[]
for i in range(7):
    c=S.value(g.run("get %s._replayCam.Camera.GameObject"%RC,errors_ok=True)[0]); r.shot("blur%d"%i); g.run("wait 0.4")
show("clock",x.get(r,"_clock.T"),"held own animals",g.get("static:ForestOverlay.Game.ReplayAnimals","Count")); S.hold(r); b("set %s None"%MB,"get %s"%MB); x.leave(r); show(errs(mk)); sheet("blur-z",["blur%d"%i for i in range(6)],2,".png")
