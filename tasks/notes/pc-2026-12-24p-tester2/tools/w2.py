from z import *
R("set %s %s._replayActionsCfg.Value true"%(P,M),"set %s %s._replayInputsCfg.Value true"%(P,M))
ts=[float(a) for a in A0] or [2.2,4.6,6.4,9.5,12.9,13.6,14.2,18,21.6,24.5,30,47]
import re
n=[]
for i,a in enumerate(ts):
    seek(a); R("set %s %s.Paused true"%(P,C),"wait .7","shot wt%d"%i); n.append("wt%d"%i)
shot(*n); sheet(n,"wt.jpg",760,3)
