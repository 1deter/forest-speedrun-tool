import sys,os,re,time; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import quick as q
q.bridge(["set "+q.FT+" SpikeMs 10","restart s-ccc913b05e0d","wait 5"]); out=open(sys.argv[1],"a")
for v in ["true","false"]*3:
    pos=os.path.getsize(q.LOG)
    t=q.bridge(["set static:ForestOverlay.Game.PerfPatches RestoreLessLateWork "+v,q.SPK,"restart s-ccc913b05e0d","wait 5",q.SPK])
    for _ in range(40):
        ls=re.findall(r"Spikes: .*\n",q.log_since(pos))
        if len(ls)>=2: break
        time.sleep(.25)
    f=[(int(b),int(a)) for a,b in re.findall(r"(\d+) ms \(frame (\d+)\)",ls[-1])]
    a=[(x-f[0][0],m) for x,m in f]
    s="LessLateWork %-5s >=25 ms: %d, >=50: %d, sum of >=10 ms: %d ms | %s"%(v,sum(m>=25 for _,m in a),sum(m>=50 for _,m in a),sum(m for _,m in a)," ".join("+%d:%d"%x for x in a if x[1]>=25))
    print(s,flush=True); out.write(s+"\n")
q.bridge(["set static:ForestOverlay.Game.PerfPatches RestoreLessLateWork true"])
