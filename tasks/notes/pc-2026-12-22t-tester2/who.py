import b,sys
n,sp,mode=sys.argv[1:4]; E="call static:RD%sEn "%n; T="call BepInEx_Manager OverlayPlugin._host._modules[practicerun].ToggleReplayCamera"
L=["setting game.enemies RESPAWN","restart "+sp,"wait 4"]+(["setting game.enemies STAY DEAD"] if mode=="STAY" else [])+[E+"Mark",T,"wait 0.1",E+"Since","wait 0.4",E+"Since","wait 1",E+"Since","wait 3",E+"Since",T,"wait 1",E+"Since","echo RESTART","restart "+sp,"wait 3",E+"Since","wait 6",E+"Since","setting game.enemies RESPAWN","echo RESTART RESPAWN","restart "+sp,"wait 3",E+"Since"]
for c,r in b.run("\n".join(L),110):
    r=[x for x in r if "ok (" not in x and "__done" not in x]
    if c.startswith(("call static","echo RE")): print(c[-8:]," / ".join(r)[:420])
