"""loads.py <n> <tag> <kind quick|full|cp> <arg> <spot> <run> <t,t,..>: WATCH, a load at the replay's clock t (-1: no replay, the control), 12 s watched, then Esc's end called"""
import b,sys,re,os
n,tag,kind,arg,sp,run,ts=sys.argv[1:8]; P="call static:RD"+n; O="C:/ForestCopies/t26/out-c/"; LOG=r"C:\ForestCopies\2\BepInEx\LogOutput.log"
secs=26 if kind=="full" else 12
for t in ts.split(","):
    pos=os.path.getsize(LOG); f=O+"%s_%s.txt"%(tag,t)
    L=["set static:Cheats GodMode true","restart "+sp,"waitidle 30",*os.environ.get("PRE","wait 0").split(";"),"wait 3",P+"En Brief",P+"Lo Arm %s %s %s %d"%(t,kind,arg,secs)]
    if float(t)>=0: L+=[P+"Rep Watch C:/ForestCopies/t26/runs/%s.run %s"%(run,sp),"wait %.1f"%(float(t)+1.2)]
    for c,r in b.run("\n".join(L),100):
        if "Brief" in c or "Watch" in c or "rror" in " ".join(r): print(c[-30:],"|"," ".join(r)[:230])
    r=b.run("\n".join(["wait %d"%(secs+1),P+"Lo Save "+f,"player",P+"Rep Stop","wait 1","player","shot %s_%s"%(tag,t.replace(".","_").replace("-","m"))]),100)
    print("== %s t %s"%(tag,t)); print(open(f).read()); print("Esc's end:",r[2][1][:1],"->",r[5][1][:1])
    for l in open(LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
        if re.search(r"Replay camera: (on|off|the runner put|the put)|Replay (world|breaks)|ended|cave sw|hands put|rror|xception|not restored",l): print("  LOG",l[31:200])
