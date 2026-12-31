g.run("release all","tp 981.5 64.5 -593.7 270","wait 3"); refind(); c=keep()["c"]; show(d.here(r),zone(c))
b("type GreebleZonesManager all","fields %s GreebleZone"%c,"fields %s GreebleZone.Data"%c,"get static:TheForest.Utils.Scene GreebleZonesManager","get static:GreebleZonesManager _greebleZonesData")
b("type GreebleZone 40 max=20","fields %s GreebleZone.InstanceData[0]"%c)
