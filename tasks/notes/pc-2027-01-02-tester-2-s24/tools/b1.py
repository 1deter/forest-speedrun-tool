# a sled pushed by the real keys, outside a run: does it go?
PLOT=(618.0,-711.0); b=BB
g.run("release all","tab close"); b.clean(r); b.must(r,"LogSled",*PLOT,back=8)
fd=b.of(r,"activateSledPush",*PLOT,9); show(fd); h,at=fd[0][0],fd[0][1]
g.run(b.ALL.probe("Stand",at[0],at[2]-1.5,0),"wait 1"); r.shot("sl-a")
slp=lambda:[round(v,1) for v in S.nearest(r,"activateSledPush",30)[0][1]]
r.real("key",0,0x12,0.1); g.run("wait 2"); r.shot("sl-b"); show("after E",slp(),g.get(LP,"AnimControl.carry"),[S.value(q) if not q.error else q.error[:60] for q in g.run("get static:TheForest.Utils.LocalPlayer SpecialActions.PlayerPushSledAction._pushing","get static:TheForest.Utils.LocalPlayer FpCharacter.PushingSled",errors_ok=True)])
p0=slp(); r.real("key",0,0x11,5.0); show("after W 5 s",p0,slp()); r.shot("sl-c")
sheet("sled-try",["sl-a","sl-b","sl-c"],3,".png")
