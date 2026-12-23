import importlib.util as u,sys,collections,json
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\gifted-turing-69ec77\scripts"; sys.path.insert(0,W)
m=u.spec_from_file_location("ab",W+r"\all-blueprints.py"); ab=u.module_from_spec(m); m.loader.exec_module(ab)
T=json.load(open("../out/hy.json"))["T"]; ks=json.load(open("../out/hy_k.json")); rd=lambda n,w,k:ab.things(open("../out/hy/%s.%s.%d.txt"%(n,w,k),encoding="utf-8").read())
print("roots in the run:",{n:collections.Counter(x.root for x in rd(n,"run",k)).most_common(5) for k,n in ks if k in(3,9)})
print("roots in the replay:",{n:collections.Counter(x.root for x in rd(n,"w",k)).most_common(4) for k,n in ks if k in(3,9)})
prev={}
for k,n in ks:
    a=[x for x in rd(n,"run",k) if not x.root.startswith("ForestOverlay")]; b=rd(n,"w",k)
    d=[x for x in ab.differences(a,b) if x[0]!="layer"]; mv=[x[2] for x in d if x[0]=="moved"]
    ch=collections.Counter(x[0] for x in ab.differences(prev[n],a)) if n in prev else {}
    print("%5.1f %-20s run %d replay %d | %s %s | the run itself changed: %s"%(T[k][0],T[k][1],len(a),len(b),dict(collections.Counter(x[0] for x in d)),[(x[0],x[1].mesh,x[2]) for x in d][:4],dict(ch))); prev[n]=a
