import os,re,sys,time,json
d=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\bridge"
inp=os.path.join(d,"in.txt"); out=os.path.join(d,"out.txt")
def send(lines,timeout=300):
    off=os.path.getsize(out)
    tmp=os.path.join(d,"in.tmp")
    open(tmp,"w",encoding="utf-8").write("\n".join(lines)+"\n"); os.replace(tmp,inp)
    end=time.time()+timeout
    while time.time()<end:
        time.sleep(1)
        if os.path.exists(inp): continue
        t=open(out,encoding="utf-8",errors="replace").read().encode("utf-8")[off:].decode("utf-8","replace") if False else open(out,"rb").read()[off:].decode("utf-8","replace")
        if t.count("\n> #")+t.startswith("> #") >= len(lines) and re.search(r"-- \d+ command|ok \(|error",t.splitlines()[-1] if t.strip() else ""):
            return t
    raise SystemExit("timeout")
t=send(["type GreebleZone max=2000"],60)
zs=[]
for l in t.splitlines():
    m=re.match(r"#(\d+)\s+(.+?)\s+\(([-\d.]+), ([-\d.]+), ([-\d.]+)\)",l)
    if m: zs.append((m.group(1),m.group(2),float(m.group(3)),float(m.group(4)),float(m.group(5))))
print(len(zs),"zones", t[:200].replace("\n","|"))
res=[]
B=400
for i in range(0,len(zs),B):
    chunk=zs[i:i+B]
    t=send(["get #%s GreebleZone.instances.Length"%z[0] for z in chunk],300)
    # split into blocks per command
    blocks=re.split(r"(?m)^> #\d+ ",t)[1:]
    for z,b in zip(chunk,blocks):
        m=re.search(r"instances\.Length = (\d+)",b)
        res.append(dict(h=z[0],name=z[1],pos=z[2:],n=int(m.group(1)) if m else None,err=None if m else b.strip().splitlines()[1][:60] if len(b.strip().splitlines())>1 else b[:60]))
json.dump(res,open(sys.argv[1],"w"))
print(len(res),"done; with array",sum(1 for r in res if r['n'] is not None),"sum",sum(r['n'] or 0 for r in res))
