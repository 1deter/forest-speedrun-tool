from z import *
print(R("get %s %s._replayActionsCfg.Value"%(P,M),"get %s %s._replayInputsCfg.Value"%(P,M),"get %s %s.Speed"%(P,C))[0].lines)
L=[("a",4.6),("b",13.5),("c",16.3),("d",21.3),("e",24.0),("f",48.2)]
for n,a in L: seek(a); R("set %s %s.Paused true"%(P,C),"set %s %s._tuck._until 9999999"%(P,M),"wait .7","shot wa"+n)
shot(*["wa"+n for n,_ in L]); sheet(["wa"+n for n,_ in L],"wa.jpg",1000,2)
