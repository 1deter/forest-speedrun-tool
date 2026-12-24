from d import *
ns=[]
for a in sys.argv[1:]:
    out=a[0]=="x"; d=a.lstrip("x"); n="q_"+a.replace(".","")
    c=list(IN)
    if out: c+=["press Take","wait 5.5",CAVES,"axis Vertical -1 1.5","wait 1.7"]
    p=log_size(); c+=["press Take","wait "+d,"player",HELD,"restore q3surf"]
    c+=["player","wait 1","player","shot "+n]
    for i in range(3): c+=["wait 1.2","player"]
    c+=[HELD,"axis Vertical 1 0.6","wait 0.8","player"]
    t=bridge(c); print("==",a,re.findall(r"IsInCaves = (\w+)",t),pl(t)); print("   held",[re.findall(r"\] (\d+)",b) for b in t.split("HeldIds() returned")[1:]]); lg(p); ns.append(n)
sheet(ns,"S_"+"_".join(sys.argv[1:]).replace(".",""))
