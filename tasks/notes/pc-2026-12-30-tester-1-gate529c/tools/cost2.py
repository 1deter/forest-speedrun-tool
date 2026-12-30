"""Costs of the recorder (rec) and of a replay (rep): windows of 5 s, each from zero."""
import cost
REC=REP="overlay::SampleActors;overlay::BodyNow;overlay::Tick;overlay::TickReplayCamera;overlay::DrawScreen;overlay::DrawScreenAlways;overlay::BeforeCull"
KEYS=("RunRecorder.SampleActors","PracticeRunModule.Tick","PracticeRunModule.TickReplayCamera","PracticeRunModule.DrawScreen","PracticeRunModule.DrawScreenAlways","ReplayAnimals.BeforeCull")
def begin(r,s,what):
    cost.WHAT=what; g=r.g; DV=g.mod("debugview"); P=cost.e2e.PLUGIN
    g.run("set %s %s._profilerExtraCfg.Value %s"%(P,DV,what),"call %s %s.ToggleProfiler"%(P,DV),"wait 4")
    n=int(s.number(g.run("get %s._count"%cost.T_)[0]) or 0); names=g.run(*["get %s._names[%d]"%(cost.T_,i) for i in range(n)])
    return [(i,k) for i,b in enumerate(names) for k in KEYS if '"%s"'%k in " ".join(b.lines)]
