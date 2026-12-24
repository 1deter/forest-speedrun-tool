"""sp1.py <label> <rounds> [cmds before..]: rounds of 40 s, frames >= SpikeMs with their second in the round"""
from h import *
lab,n=sys.argv[1],int(sys.argv[2]); pre=sys.argv[3:]
FT="static:ForestOverlay.Game.FrameTimer"; GCC="call static:System.GC CollectionCount 0"
for l in R(["set "+FT+" SpikeMs 4.5"]+pre+["wait 2"]).splitlines():
    if "error" in l or "_next" in l and "=" in l: print("  ",l[:150])
front()
for i in range(n):
    t=R(["call "+FT+" Spikes",q.FR,q.RT,GCC,"wait 40",q.FR,q.RT,GCC,"call "+FT+" Spikes"],90)
    b=q.blocks(t); f0,f1=[q.num(x[1]) for x in b if x[0]==q.FR]; r0,r1=[q.num(x[1]) for x in b if x[0]==q.RT]; g0,g1=[q.num(x[1]) for x in b if x[0]==GCC]
    s=[x for x in b if x[0].endswith("Spikes")][-1]; k=(r1-r0)/(f1-f0); fs=[(int(a),int(f)) for a,f in re.findall(r"(\d+) ms \(frame (\d+)",str(s[1])) if int(f)>=f0+2]
    ts=[(f-f0)*k for _,f in fs]
    print("%s #%d: %.0f fps, GC +%d, %d frames: "%(lab,i+1,1/k,g1-g0,len(fs))+" ".join("%d@%.1f"%(a,t) for (a,_),t in zip(fs,ts))); print("     gaps",["%.1f"%(b-a) for a,b in zip(ts,ts[1:])],flush=True)
