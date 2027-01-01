v=g.get(e2e.PLUGIN,g.mod("upload")+"._token.Value"); show("site token","empty" if not (v or "").strip('"') else "set"); show("url",g.get(e2e.PLUGIN,g.mod("upload")+"._url.Value"))
x.calm(r); g.run("tp %.2f %.2f %.2f 270"%CN,"wait 4"); R("as found")
take("Meds",0); take("Meds",1); take("Coins (1)",0); beside(); g.run("wait 5"); a=R("taken, 5 s"); r.shot("1-taken")
capt("t546-a"); b1=R("5 s after the capture"); cmp(a,b1,"step 1"); beside(); r.shot("1-after")
