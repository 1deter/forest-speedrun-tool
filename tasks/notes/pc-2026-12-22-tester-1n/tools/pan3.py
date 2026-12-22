from pan1 import *
def swing(): front(); I.mouse(0,0,0,2); time.sleep(.08); I.mouse(0,0,0,4); time.sleep(1.3)
p=os.path.getsize(q.LOG)
for k in range(2):
    swing(); b=panels()[0]; R(["restart zzpan","wait 2"]); n,l=panels(); print("cave",k,"after a swing",b,"-> quick load in place",n,"doubles",n-len(set(l)))
S("pan3a",w=800); print("\n".join(x[:200] for x in log(p,"PanelKeeper|rebuilt")))
t=R(["type BreakWoodSimple 12"]) if 0 else ""
R(["tp 40.5 82.2 667.5 315","wait 3"]); t=R(["type BreakWoodSimple 6"]); print("surface",P(),t[:700]); S("pan3b",w=800)
