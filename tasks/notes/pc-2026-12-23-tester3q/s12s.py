"""s12s.py: the s12 run again, sought to the live stops (and the bomb's flight); one shot each"""
import wp,b,json
T=json.load(open(r"C:\ForestCopies\x3\out\s12.json")); S="s-51a000000003"
P=[(n,t+0.05) for n,t in zip("abcdefghij",T)]+[("k",18.4),("l",19.4),("m",23.5),("n",24.5),("o",25.5)]
L=["R.Watch C:/ForestCopies/x3/runs/s12.run.fpk "+S,"wait 6","R.View FirstPerson"]
for n,t in P: L+=["R.Seek %.2f"%(t-0.15),"wait 0.1","shot q12"+n,"R.State"]
for c,t in wp.go("\n".join(L+["R.Stop"]),75,True):
    if "State" in c or "rror" in t: print(t[24:90])
