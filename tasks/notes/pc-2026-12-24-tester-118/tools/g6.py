from g5 import *
import shutil
OX,OZ=566,896; H="call static:Hq5 "; PR="BepInEx_Manager OverlayPlugin._host._modules[practice]"; D6=os.path.abspath("../../g6").replace("\\","/")
def dll5(): R(["call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t70/dll/Hq5.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear"])
def st(n):
    R(["type Cook 5000 all",H+"State %s/%s.txt"%(D6,n)]); L=[l for l in open(D6+"/%s.txt"%n).read().splitlines() if l.startswith(("food","fire %d,%d"%(OX,OZ)))]; o=[]
    for l in L:
        m=re.match(r"food (\S+) (#-?\d+) (\S+?)\|age ([\d.]+)\|done [^|]*\|(\w+)",l)
        if not m: continue
        m=list(m.groups()); m=[0,m[0],"#%d"%(int(m[1][1:])+4)]+m[2:]
        g=[re.findall(r"-?\d+\.?\d*(?:E-?\d+)?",x.split("=",1)[1])[:3] for x in R(["get %s Transform.position"%m[2],"get %s Transform.eulerAngles"%m[2]]).splitlines() if x.startswith("Transform.")]
        if len(g)<2 or not g[0]: print("unread",m); continue
        if abs(float(g[0][0])-OX)<3 and abs(float(g[0][2])-OZ)<3: o.append((m[2],m[3][:16],float(m[4]),m[5],[float(v) for v in g[0]],[float(v) for v in g[1]]))
    return sorted(o,key=lambda a:-a[2])
def show(t,a): print(t," ; ".join("%s %s age %.1f %s at %s rot %s"%x for x in a) or "no food",flush=True)
def kill(): 
    for x in st("k"): R(["destroy %s"%x[0]])
    R(["wait .3"])
def off(a,ref):
    """each piece against the nearest reference piece: cm, degrees"""
    r=[]
    for x in a:
        b=min(ref,key=lambda y:sum((p-w)**2 for p,w in zip(x[4],y[4]))); d=sum((p-w)**2 for p,w in zip(x[4],b[4]))**.5; e=max(abs((p-w+180)%360-180) for p,w in zip(x[5],b[5])); r.append("%.2f cm %.2f deg"%(d*100,e))
    return "n %d of %d: "%(len(a),len(ref))+", ".join(r)
def fire(): return re.search(r"(#-?\d+) +\S.*?\(56[67][.\d]*, [\d.]+, 89[567]",R(["type Fire2 5000 all"]))
def put(i=0):
    h=fire(); h and R(["call %s Fire2.set_Fuel 400"%h.group(1)]); t=R([H+"Steak %d %d %d 1"%(OX,OZ,i)]); return t.split("returned")[-1][:60].strip()
def mkspot(i):
    x,y,z=[float(v) for v in re.findall(r"-?\d+\.?\d*",P())]; R(["capture %s-src"%i,"wait .5"]); os.makedirs(FO+"/savestates/segments",exist_ok=True); shutil.copyfile(FO+"/savestates/%s-src.fosave"%i,FO+"/savestates/segments/%s.fosave"%i)
    open(FO+"/segments/%s.txt"%i,"w").write("[segment]\nid       = %s\nname     = %s\ncategory = Segments\nspawn    = %.2f %.2f %.2f 0 0\nstart    = zone %.2f %.2f %.2f 3\nend      = zone %.2f %.2f %.2f 3\n"%(i,i.replace("-"," "),x,y,z,x,y+40,z,x,y+90,z)); R(["call %s.Reload"%PR,"select "+i])
def rs(i,ref,tag,full=False):
    p=os.path.getsize(q.LOG); R(["restore %s-src load"%i if full else "restart "+i,"wait 1"]); 
    if full: dll5()
    a=st(tag+"1"); R(["wait 4"]); b=st(tag+"5"); S(tag,w=900); print("==",tag,"| 1 s",off(a,ref),"| 5 s",off(b,ref),"|",[(x[0],"%.1f"%x[2],x[3]) for x in a]); print("   ","\n    ".join(l[:210] for l in log(p,"FoodKeeper|xception|Warning")[-3:]),flush=True); return a
