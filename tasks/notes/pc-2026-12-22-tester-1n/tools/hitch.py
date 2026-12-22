"""hitch.py <spot> [n]: frames of 10 ms and more in the 3 s after each surface quick load, and the keeper's scan lines"""
import sys,re,quick as q
sp=sys.argv[1]; n=int(sys.argv[2]) if len(sys.argv)>2 else 6
q.bridge(["set "+q.FT+" SpikeMs 10","select "+sp,"restart "+sp,"wait 4"])
for i in range(n):
    t,l=q.one(["restart "+sp],4,False); s=t[t.rfind("Spikes"):]
    ms=[float(x) for x in re.findall(r"(\d+(?:\.\d+)?) ms",s)]
    print(i,"PanelKeeper lines",[x[-70:] for x in l.splitlines() if "PanelKeeper" in x],"done",re.findall(r"in place: done in (\d+) ms",l)); print("   ",re.sub(r"\s+"," ",s)[:420])
