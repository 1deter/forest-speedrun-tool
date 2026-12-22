"""stream.py <label> <x,y,z> <r>: step 7. Captures, makes a `kept` copy, then for each of kept / unloaded: opens every suitcase
and crate, collects the pickups within r, restores, lists what is whole again."""
import quick as q,re,sys,os,shutil,time
lab,pos,r=sys.argv[1:4]; out=open("../notes/pr107-streaming-88a778ee.txt","a",encoding="utf-8")
def say(s): print(s,flush=True); out.write(s+"\n"); out.flush()
ST=os.path.join(os.path.dirname(q.DIR),"savestates")
def ls(T):
    t=q.bridge(["type %s %s all max=200"%(T,r)])
    return [(h,p,tuple(float(v) for v in c.split(",")),"inactive" not in e) for h,p,c,e in re.findall(r"(?m)^(#-?\d+)  (.+?)  \(([^)]*)\)([^\n]*)$",t)]
def short(p): return re.sub(r"\(Clone\)\d*","",p.replace("Pooling/Pool_Greebles/","").replace("Pooling/Pool_PickUps/","PP/"))
def state():
    s={}
    for T in ("PickUp","SuitCase","BreakCrate","CutBush2"):
        for h,p,c,a in ls(T): s[(T,short(p),tuple(round(v,1) for v in c))]=(a,h)
    return s
def diff(a,b):
    A={k for k in a if a[k][0]}; B={k for k in b if b[k][0]}; return sorted(A-B),sorted(B-A)
def fmt(l): import collections as C; return "; ".join("%dx %s"%(n,k) for k,n in sorted(C.Counter("%s %s"%(k[0],k[1]) for k in l).items())) or "none"
x,y,z=pos.split(","); q.bridge(["tp %s %s %s"%(x,y,z),"wait 6","capture s7-"+lab])
time.sleep(.5); src=os.path.join(ST,"s7-%s.fosave"%lab); b=open(src,"rb").read(); i=b.find(b"streaming = "); print(b[i:i+22])
assert b.count(b"streaming = unloaded")==1; open(os.path.join(ST,"s7-%s-k.fosave"%lab),"wb").write(b.replace(b"streaming = unloaded",b"streaming = kept"))
LID="get %s Animation.isPlaying"
for name,tag in (("s7-%s"%lab,"unloaded"),("s7-%s-k"%lab,"kept")):
    q.bridge(["restore "+name,"wait 4"]); a=state()
    cr=[v[1] for k,v in a.items() if k[0]=="SuitCase" and v[0]]; bc=[v[1] for k,v in a.items() if k[0]=="BreakCrate" and v[0]]
    pk=[v[1] for k,v in a.items() if k[0]=="PickUp" and v[0]]
    e=q.bridge(["call %s PickUp.Collect"%h for h in pk[:8]]+["call %s SuitCase.Hit 100"%h for h in cr]+["call %s BreakCrate.Hit 100"%h for h in bc]+["wait 2","shot s7-%s-%s-open"%(lab,tag),"wait 0.3"])
    m=state(); g,n=diff(a,m); say("== %s %s: opened %d suitcase/crate(s), broke %d, collected %d"%(lab,tag,len(cr),len(bc),len(pk[:8]))); say("  gone after: "+fmt(g)); say("  new after: "+fmt(n))
    er=[l for l in e.splitlines() if "error" in l]; 
    if er: say("  errors "+str(er[:4]))
    p=os.path.getsize(q.LOG); q.bridge(["restore "+name,"wait 3","shot s7-%s-%s-back"%(lab,tag),"wait 0.3"]); 
    f=state(); g,n=diff(a,f); say("  3 s after the restore, missing against before: "+fmt(g)); say("  extra: "+fmt(n))
    say("  log: "+" / ".join(l.strip()[60:420] for l in q.log_since(p).splitlines() if "in place: done" in l or "Exception" in l))
