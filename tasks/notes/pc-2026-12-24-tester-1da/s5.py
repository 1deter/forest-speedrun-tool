from d import *
A=("650 95.05 -693 0 0","650 95.05 -693 3 3 3","650 95 -664 30 60 3")
if sys.argv[1]=="set":
    spot("zza","zz state",*A,state="q3surf"); spot("zzk","zz keep",*A,state="q3surf",extra="keep     = loaded\n"); spot("zzn","zz none",*A); reload(); print(bridge(["spots zz"])[:900]); sys.exit()
ns=[]
for a in sys.argv[1:]:
    cmd,d=a.rsplit("@",1); cmd=cmd.replace("_"," "); n="s5"+re.sub(r"\W","",a); p=log_size()
    t=bridge(["restore q3surf","wait .8"]+IN+[HELD,"press Take","wait "+d,"player",cmd,"player","wait 1","shot "+n]+["wait 1.3","player"]*3+[HELD,"axis Vertical 1 0.6","wait .8","player"])
    print("==",a,held(t),[l for l in t.splitlines() if "error" in l]); print("\n".join(raw(t))); lg(p,r"xception|MoveWatch|ended|keep loaded|Restart"); ns.append(n)
sheet(ns,"S5"+re.sub(r"\W","",sys.argv[1]),3,560)
