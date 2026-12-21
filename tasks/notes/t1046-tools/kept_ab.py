import sys,os,re,time; sys.path.insert(0,os.path.dirname(os.path.abspath(sys.argv[0])))
import quick as q
q.bridge(["set "+q.FT+" SpikeMs 10"])
for name in ["psj-kept","psj-surface"]*3:
    pos=os.path.getsize(q.LOG)
    q.bridge([q.SPK,"restore "+name,"wait 6",q.SPK]); time.sleep(1.2)
    ls=re.findall(r"Spikes: .*",q.log_since(pos)); 
    f=[(int(b),int(a)) for a,b in re.findall(r"(\d+) ms \(frame (\d+)\)",ls[-1])]
    print(name,"n>=25:",sum(1 for x in f if x[1]>=25),"sum>=10:",sum(x[1] for x in f),[(a-f[0][0],b) for a,b in f if b>=25],flush=True)
q.bridge(["set "+q.FT+" SpikeMs 25"])
