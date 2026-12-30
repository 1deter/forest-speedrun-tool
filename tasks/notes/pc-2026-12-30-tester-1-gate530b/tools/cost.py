"""Recorder's whole cost (RunRecorder.SampleActors: actors, props, menus, book, options rows; RunRecorder.Tick) in windows of 5 s, each from zero, while a run records."""
import ctypes,math
import e2e
T_="static:ForestOverlay.Game.GameProfiler Table"
q=ctypes.c_longlong(); ctypes.windll.kernel32.QueryPerformanceFrequency(ctypes.byref(q))
WHAT="overlay::SampleActors;RunRecorder::Tick;RunRecorder::BodyNow"
def on(r,s):
    g=r.g; DV=g.mod("debugview")
    g.run("set %s %s._profilerExtraCfg.Value %s"%(e2e.PLUGIN,DV,WHAT),"call %s %s.ToggleProfiler"%(e2e.PLUGIN,DV),"wait 4")
    n=int(s.number(g.run("get %s._count"%T_)[0]) or 0); names=g.run(*["get %s._names[%d]"%(T_,i) for i in range(n)])
    return [(i,k) for i,b in enumerate(names) for k in ("SampleActors","RunRecorder.Tick","BodyNow") if k in " ".join(b.lines)]
def off(r):
    g=r.g; DV=g.mod("debugview")
    g.run("call %s %s.ToggleProfiler"%(e2e.PLUGIN,DV),'set %s %s._profilerExtraCfg.Value ""'%(e2e.PLUGIN,DV),errors_ok=True)
def win(r,s,ix,move=None,sec=4):
    g=r.g; g.run("call %s.Reset"%T_)
    if move: move()
    else: g.run("wait %g"%sec)
    v=[s.number(b) for b in g.run(*["get %s.%s[%d]"%(T_,f,i) for i,_ in ix for f in ("_ticks","_calls","_maxTicks")])]
    return {k:(round(1000*v[3*j]/q.value/max(1,v[3*j+1]),4),round(1000*v[3*j+2]/q.value,3),int(v[3*j+1])) for j,(i,k) in enumerate(ix)}
