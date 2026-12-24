"""lk3.py <loads> <first>: that many full loads from in game (restore zzleak load), each timed"""
import sys,time; from cr import *
n,k=int(sys.argv[1]),int(sys.argv[2])
for i in range(k,k+n):
    p=log_size(); t=time.time(); r=bridge(["restore zzleak load","wait 1.5","get static:TheForest.Utils.LocalPlayer FpCharacter.enabled"],100)
    print("load %d %.1f s priv %.0f %s"%(i,time.time()-t,mem()[0],"enabled = True" in r),[l[:150] for l in r.splitlines() if re.search("rror|refus|fail",l)][:2],len(log_since(p,"xception"))); sys.stdout.flush()
