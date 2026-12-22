"""norep.py <n> <spot> <savestate|restart|alone> <gap,..>: NO replay: a restart, then `gap` s later a quick load / a second restart (alone: only the one restart, 4 s after the last); lists and EnemyKeeper lines"""
import b,sys,re,os
n,sp,s,gs=sys.argv[1:5]; P="call static:RD"+n; LOG=r"C:\ForestCopies\2\BepInEx\LogOutput.log"
for g in gs.split(","):
    pos=os.path.getsize(LOG)
    L=["restart "+sp,"waitidle 30"]+([] if s=="alone" else ["wait "+g,"restore "+s if s!="restart" else "restart "+sp,"waitidle 30"])+["wait 10" if s!="alone" else "wait 4",P+"En Brief"]
    x=[re.sub(r".*returned|, within.*","",r[0]) for c,r in b.run("\n".join(L),60) if "Brief" in c]; print("no replay",s,"gap",g,x[-1])
    for l in open(LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
        if "families:" in l: print("    FAM",re.search(r"families: [^|]*",l)[0])
        if re.search(r"EnemyKeeper: |xception|not restored",l): print("    LOG",l[:200])
