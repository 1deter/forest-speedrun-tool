h=BB.of(r,"activateSledPush",618,-711,12)[0][0]; PF="get %s.%%s"%LP
show([l[:200] for l in g.run("call %s activateSledPush.enableSled"%h,"wait 1.8",errors_ok=True)[0].lines])
PL_=lambda:nums(g.run("get static:TheForest.Utils.LocalPlayer Transform.position")[0])
show("after grab",slp(),PL_(),g.run("get static:TheForest.Utils.LocalPlayer FpCharacter.PushingSled","get static:TheForest.Utils.LocalPlayer FpCharacter.enabled","find PushSled 30",errors_ok=True)[0].lines)
r.shot("sl-d"); r.real("key",0,0x11,4.0); show("after W",slp(),PL_()); r.shot("sl-e")
r.real("key",0,0x1e,1.5); r.real("key",0,0x11,3.0); show("after A, W",slp(),PL_()); r.shot("sl-f"); sheet("sled-try",["sl-d","sl-e","sl-f"],3,".png")
i=Image.open(r.folder/"sled-try.jpg"); i.thumbnail((1700,400)); i.save(r.folder/"s.jpg")
