"""sp2.py <label> <n>: a practice restart, then 20 s of frames >= 4.5 ms"""
from h import *
FT="static:ForestOverlay.Game.FrameTimer"; front()
R(["set "+FT+" SpikeMs 4.5"])
for i in range(int(sys.argv[2])):
    t=R(["restart s-28a000000006","waitidle 20","wait 1","call "+FT+" Spikes",q.FR,q.RT,"wait 20",q.FR,q.RT,"call "+FT+" Spikes"],60)
    b=q.blocks(t); f0,f1=[q.num(x[1]) for x in b if x[0]==q.FR]; r0,r1=[q.num(x[1]) for x in b if x[0]==q.RT]; k=(r1-r0)/(f1-f0)
    fs=[(int(a),int(f)) for a,f in re.findall(r"(\d+) ms \(frame (\d+)",str([x for x in b if x[0].endswith("Spikes")][-1][1]))]
    print("%s #%d: %.0f fps "%(sys.argv[1],i+1,1/k)+" ".join("%d@%.1f"%(a,(f-f0)*k) for a,f in fs if f>=f0+2),flush=True)
