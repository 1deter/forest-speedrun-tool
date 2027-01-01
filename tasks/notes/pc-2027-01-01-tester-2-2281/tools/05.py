SH="e2e-t2281-hang"
def prep(r): g.run("tp -553 -2.6 844 200","wait 1",*S.tilt(20)); show("before",full(enemies(60))); return ["tp -553 -2.6 844 200"]
fl=filed(SH,60,CV); show("file",fl); MP=pair_up(enemies(60),fl)
for h in ("quick","restart"): trial("h-"+h,SH,CV,how=h,mp=MP,secs=2 if h=="quick" else 2,n=8,gap=0.15,shot=False); show("  end",full(enemies(60)))
