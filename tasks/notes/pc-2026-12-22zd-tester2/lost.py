"""lost.py <n> <tag> <kind spot|quick|full|cp> <arg> <spot> <run> <t,t,..> [secs]: WATCH, then a restart / load at the replay's clock t; the enemy lists each second, the live count each 3 s; EnemyKeeper's log lines"""
import b,sys,re,os
n,tag,kind,arg,sp,run,ts=sys.argv[1:8]; secs=int(sys.argv[8]) if len(sys.argv)>8 else 11
P="call static:RD"+n; O="C:/ForestCopies/t27/out/"; LOG=r"C:\ForestCopies\2\BepInEx\LogOutput.log"
for t in ts.split(","):
    pos=os.path.getsize(LOG); f=O+"%s_%s.txt"%(tag,t)
    L=["set static:Cheats GodMode true","restart "+sp,"waitidle 30","wait 4",P+"En Brief",P+"Lo Arm %s %s %s %d"%(t,kind,arg,secs)]
    if float(t)>=0: L+=[P+"Rep Watch C:/ForestCopies/t27/runs/%s.run %s"%(run,sp)]
    L+=["wait %.1f"%(max(float(t),0)+secs+2.5),P+"Lo Save "+f,P+"En Brief","shot %s_%s"%(tag,t.replace(".","_").replace("-","m"))]
    br=[]
    for c,r in b.run("\n".join(L),100):
        x=" ".join(r)
        if "Brief" in c: br.append(re.search(r"shown (\d+)",x)[1]+" ["+",".join(re.findall(r"\w (\d+), (?!within)",x)[:6])+"]")
        elif "rror" in x and "no reply line" not in x: print(c[-40:],x[:200])
        elif "Watch" in c and "found" not in x: print(x[:200])
    d=open(f).read().splitlines(); lv=[re.sub(r"\s+"," ",l.strip()) for l in d if re.search(r"\+\d+\.\d (live|  ?\w{4}\d)| Cann|EXC|LOAD|restarted|callback",l) and "cam " not in l]
    print("==",tag,t,"| before",br[0],"| end",br[1],"|",lv[0] if lv else "NO LOAD"); print("   "," / ".join(re.sub(r"(live \d+)?.*?Cann(\d+).*",lambda m:(m[1] or "")+" C"+m[2],l) for l in lv[1:]))
    for l in open(LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
        if "families:" in l: print("    FAM",re.search(r"families: [^|]*",l)[0])
        if re.search(r"EnemyKeeper: (waited|\d+ cann)|xception|not restored|did not",l): print("    LOG",l[:230])
