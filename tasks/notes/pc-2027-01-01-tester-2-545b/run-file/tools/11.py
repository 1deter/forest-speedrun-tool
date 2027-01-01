S="static:TheForest.Utils.LocalPlayer"; LK=lambda: g.get(S,"FpCharacter.Locked"); L.close(r); g.run("wait 1"); show("line shut, locked",LK())
for c in ("press Lighter 5","press Fire1 5","press Lighter 5","press Fire1 5","press Fire1 5","press Take 5"):
    if LK()=="False": break
    g.run(c,"wait 3",errors_ok=True); show(c,LK())
r.shot("11-up"); b("player")
