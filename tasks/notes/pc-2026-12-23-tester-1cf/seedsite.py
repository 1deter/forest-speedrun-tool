"""seedsite.py <port>: smoke fixture in many times: locally as 'zz many', online by made-up runners"""
import os,sys,re,json,shutil
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\elastic-rhodes-3ca0cc"; sys.path.insert(0,W+r"\scripts")
import importlib; m=importlib.import_module("site-smoke"); b="http://127.0.0.1:"+sys.argv[1]
B=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay"
s=open(m.FIXTURE,encoding="utf-8").read(); i=s.index("[attempt]"); seg=s[s.index("[segment]"):i]; att=s[i+len("[attempt]"):].lstrip()
def make(d,k,rid,name,split=None):
    f=d/12.5; o=[]
    for l in att.splitlines():
        p=l.split("|")
        if p[0]=="duration": p[1]="%.3f"%d
        elif p[0]=="splits": p[1]="%.3f"%(split or 6.25*f)
        elif p[0] in "svieb" and len(p)>2: p[1]="%.3f"%(float(p[1])*f)
        elif p[0]=="runner": p=["runner",rid,name]
        elif p[0]=="recorded": p[1]="2026-12-%02dT12:%02d:00.0000000Z"%(1+k%20,k)
        o.append("|".join(p))
    return "\n".join(o)+"\n"
seg2=re.sub(r"(?m)^name .*","name     = zz many",re.sub(r"(?m)^category .*","category = zz",seg))
open(B+r"\segments\zz-many.txt","w").write(seg2)
R=B+r"\runs\s-5a0ce0000001"; os.makedirs(R,exist_ok=True)
for k,d in enumerate([14.2,13.05,72.345,12.531,12.504,12.5,12.9,605.123]):
    open(R+r"\202612%02d_12%02d00_%.3f.run"%(1+k,k,d),"w").write(make(d,k,"r-f4d6f67f067a4ce7","me",None if k!=6 else 6.2))
for i,(n,d) in enumerate([("Alpha",6.774),("Bravo",6.77),("Charlie",65.4),("Delta",12.5)]):
    st,t=m.http(b,"POST","/api/register",{"runner":"r-%016x"%(0x2000+i),"name":n}); tok=json.loads(t)["token"]
    print(n,m.http(b,"POST","/api/runs",s[:i+0 and 0]+s[:s.index("[attempt]")]+"[attempt]\n"+make(d,i,"r-%016x"%(0x2000+i),n),tok,"text/plain"))
print(m.http(b,"GET","/api/spots")[1][:900])
