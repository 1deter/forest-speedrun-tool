# control of step 6: the same listing does reach the copies (their sprites), children and switched-off ones too
l=g.run("type UISprite 1000000 all max=5000",errors_ok=True,timeout=60)[0].lines; c=[v for v in l if "(Clone)" in v and re.search("Outline|Armor|EyeIcon|Starvation|Energy",v)]
show("UISprites listed",len(l),"of them copies of the dial",len(c),c[:3])
l=g.run("type TweenAlpha 1000000 all max=5000",errors_ok=True,timeout=60)[0].lines; show("TweenAlpha",len(l),"copies",len([v for v in l if "(Clone)" in v]))
DI=(1560,800,1900,1070); KS=range(16)
BN=[S.value(q)+"."+str(i) for i,q in enumerate(g.run(*["get %s._blinks[%d].name"%(DS,k) for k in KS],errors_ok=True))]
def vals():
    q=g.run(*["get %s._blinks[%d].value"%(DS,k) for k in KS],errors_ok=True); return tuple(y.error or S.value(y) for y in q)
low=o["at"]["low2"]["t"]
g.run(*S.stand(r,low)); r.real("click",0.1,960,500,"right"); g.run("wait 0.6"); show("cursor free",x.get(r,"_cursorFree"),"paused",x.get(r,"_clock.Paused")); r.shot("bar0"); show(r.folder/"bar0.png")
