v=g.get(e2e.PLUGIN,g.mod("upload")+"._token.Value"); show("site token","empty" if not (v or "").strip('"') else "set"); show("url",g.get(e2e.PLUGIN,g.mod("upload")+"._url.Value"))
x.calm(r); g.run("tp %.2f %.2f %.2f 270"%CN,"wait 4"); there("as found",("Meds","Coins","Coins (1)")); compact("as found")
grab("Greeble_Meds",0); grab("Greeble_Meds",1); grab("Greeble_Coins (1)",0); there("taken",("Meds","Coins","Coins (1)")); beside(); r.shot("1-taken")
