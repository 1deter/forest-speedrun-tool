import os,filecmp,shutil,sys
S=r"C:\Users\user\AppData\Local\Temp\claude\s\789663112897\scratchpad"; N=S+r"\bak"; B=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx"; L=os.path.expanduser(r"~\AppData\LocalLow\SKS\TheForest")
def ls(r): return {os.path.relpath(os.path.join(d,f),r) for d,_,fs in os.walk(r) for f in fs}
P=[(N+"\\"+x,B+"\\"+x) for x in("config","plugins","patchers")]
go=len(sys.argv)>1
for a,b in P:
    x,y=ls(a),ls(b)
    for f in sorted(y-x):
        if "\\bridge\\" not in f: print("mine, removed:" if go else "new:",f)
        if go: os.remove(os.path.join(b,f))
    if go:
        for f in x:
            t=os.path.join(b,f)
            if not os.path.exists(t) or not filecmp.cmp(os.path.join(a,f),t,False): os.makedirs(os.path.dirname(t),exist_ok=True); shutil.copy2(os.path.join(a,f),t)
        dirs={os.path.relpath(os.path.join(d,q),a) for d,ds,_ in os.walk(a) for q in ds}
        for d,ds,fs in os.walk(b,topdown=False):
            r=os.path.relpath(d,b)
            if r!="." and r not in dirs and not os.listdir(d): os.rmdir(d); print("empty folder removed",r)
        x,y=ls(a),ls(b); print("equal:",x==y and all(filecmp.cmp(os.path.join(a,f),os.path.join(b,f),False) for f in x),b[-20:])
if go: [shutil.copy2(N+"\\"+f,B+"\\"+f) for f in os.listdir(N) if f.startswith("LogOutput.log")]
r=os.path.expandvars(r"%APPDATA%\ForestOverlay\runner.txt"); print("runner.txt same",filecmp.cmp(r,N+r"\appdata\runner.txt",False))
