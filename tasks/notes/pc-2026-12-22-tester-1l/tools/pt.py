"""pt.py: Prof(names): reads the profiler's slots every few s, joins its 30 s windows; worst per window kept"""
from z import *
import ctypes
FQ=ctypes.c_longlong(); ctypes.windll.kernel32.QueryPerformanceFrequency(ctypes.byref(FQ)); FQ=FQ.value
T_="static:ForestOverlay.Game.GameProfiler Table"
class Prof:
    def __init__(s,pats):
        n=int(re.search(r"= (\d+)",R(["get %s._count"%T_])).group(1)); nm=re.findall(r'_names\[(\d+)\] = "([^"]*)"',R(["get %s._names[%d]"%(T_,i) for i in range(n)],200))
        s.sl=[(int(i),x) for i,x in nm if any(p in x for p in pats)]; s.w={i:[] for i,_ in s.sl}; s.cur={i:(0,0,0) for i,_ in s.sl}
    def read(s):
        v=[int(x) for x in re.findall(r"\] = (-?\d+)",R(["get %s.%s[%d]"%(T_,f,i) for i,_ in s.sl for f in("_ticks","_calls","_maxTicks")]))]
        for k,(i,_) in enumerate(s.sl):
            t=tuple(v[3*k:3*k+3])
            if t[1]<s.cur[i][1]: s.w[i].append(s.cur[i])
            s.cur[i]=t
    def end(s):
        for i,x in s.sl:
            w=s.w[i]+[s.cur[i]]; c=sum(a[1] for a in w); print("  %-40s mean %.4f ms  calls %d  worst by window %s"%(x[:40],1000.*sum(a[0] for a in w)/FQ/max(1,c),c,["%.2f"%(1000.*a[2]/FQ) for a in w]))
def ftime(sec):
    F="get static:UnityEngine.Time frameCount"; T="get static:UnityEngine.Time realtimeSinceStartup"
    v=[float(x) for x in re.findall(r" = ([\d.]+)",R([F,T,"wait %s"%sec,F,T],sec+60))]; return round(1000*(v[3]-v[1])/(v[2]-v[0]),3)
