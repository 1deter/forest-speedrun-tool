import sys; from lib import *
# hitches when building in a run; what stood before the run in the next one
KINDS=("Table","Bed","Cross","Platform","Shelter","LogCabin")
F="static:ForestOverlay.Game.FrameTimer"; SPENT="call static:ForestOverlay.Game.SceneWatch Spent"
def ask(*l): return [b for b in G.run(*l,errors_ok=True,timeout=60)]
def spikes(label,*l):
    r=ask("call %s Spikes"%F,*l,"wait 1","call %s Spikes"%F)
    bad=[said(b) for b in r if b.error or "FAIL" in said(b)]
    print("  %-22s %s %s"%(label,re.sub(r"\(frame \d+\)","",said(r[-1])),bad or ""),flush=True)
S=Session("s13off",list(KINDS))
with S:
    T=S.T; T.spread(); T.spot()
    T.order=[n for n in T.order if n in KINDS]
    if "Decoration_skull" in T.plots:
        x,z=T.plots["Decoration_skull"]
        for b in ask(probe("Stand",x,z-4,0),probe("Make","Decoration_skull"),"wait 0.5",probe("Aim",x,z,4),"wait 0.2",probe("Place"),"wait 1",probe("Build",x,z,9),"wait 1",T.look("Decoration_skull","own","before")): print("   ",b.cmd[-60:],said(b)[:150])
    ask("set %s SpikeMs 12"%F)
    st=lambda: G.get(P,S.M+"._timer.Status")
    G.run("tab close","select "+ab.SPOT,"go "+ab.SPOT,"wait 2",SPENT,"tp %.2f %.2f %.2f 0"%T.start,"wait 1"); print("clock",st())
    x,z=T.plots["LogCabin"]
    for n in T.order:
        x,z=T.plots[n]; w=T.width[n]; ask(probe("Stand",x,z-4,0),"wait 1.5",probe("Make",n),"wait 0.7",probe("Aim",x,z,4),"wait 0.3")
        spikes(n+" placed",probe("Place")); ask(probe("Stand",x,z-w/2-5,0),"wait 1")
        spikes(n+" finished",probe("Build",x,z,max(9.0,w/2+3)))
    x,z=T.plots["LogCabin"]; ask(probe("Stand",x,z-T.width["LogCabin"]/2-3,0),"wait 1.5")
    for i in (1,2,3): spikes("cabin hit %d"%i,probe("Use",x,z,T.width["LogCabin"]/2+3,S.f/("hit%d.log"%i)))
    spikes("nothing",); print("  first run:",said(ask(SPENT)[0]),flush=True)
print(S.f)
