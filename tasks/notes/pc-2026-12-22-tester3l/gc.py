"""gc.py <tag> <secs,secs,..>: runs at t28 flat with four woken cannibals (tester 2's ff.py); every collection and every frame over 24 ms from the restart to 5 s after the finish"""
import b,sys,re,os,quick
tag=sys.argv[1]; P="call static:RD535"; S="s-28a000000008"; F="C:/ForestCopies/x3/out/gc_%s.txt"%tag
b.run("set static:Cheats GodMode true\nset static:Cheats NoEnemies false\nset static:RD535Gc Thr 24\nset static:TheForestAtmosphere Instance.TimeOfDay 30\ncall static:TheForest.Utils.Scene WeatherSystem.AllOff",30)
for i,s in enumerate(sys.argv[2].split(",")):
    pos=os.path.getsize(quick.LOG); a=os.path.getsize(F) if os.path.exists(F) else 0
    o=b.run("\n".join(["select "+S,P+"Gc On "+F,P+"Gc Note %s_run%d_%s"%(tag,i,s),"restart "+S,"waitidle 20","wait .5","axis Vertical 1 .9","wait 1","tp 655 95.3 -686 0",P+"Kd Spawn amount_male=4 660 -680","wait 2",P+"Tr WakeAll 75","wait %s"%s,P+"En Brief","tp 650 95.3 -674 0","wait 1.2","axis Vertical 1 2.8","wait 4.5",P+"Gc Off","shot gc%d"%i,"wait .3"]),90)
    for c,r in o:
        if "rror" in " ".join(r): print("ERR",c[:80],r[:1])
        if "Brief" in c or "WakeAll" in c: print(" ".join(r)[-170:])
    L=open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace")
    m=re.search(r"finished[^\r\n]*?(\d\d:\d\d\.\d+)",L); print("=== finish",m and m[1]); print(open(F).read()[a:],flush=True)
    for l in L.splitlines():
        if re.search(r"xception|\[Error|\[Warn",l): print("LOG",l[:200])
