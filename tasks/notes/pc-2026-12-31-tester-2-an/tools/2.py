k=keep()
for n in ("case","flare"):
    show(n,zone(k[n])); c,o=inst(k[n]); show("  count",c)
    for a in o: show("  ",a)
b("get %s GreebleZone.Data"%k["case"],"fields static:TheForest.Utils.Scene GreebleZonesManager" )
for w in ("Suitcase","SuitCase","FlareCase","Crate"): b("find %s"%w)
b("get static:TheForest.Utils.Scene GreebleZonesManager._greebleZonesData.Length")
