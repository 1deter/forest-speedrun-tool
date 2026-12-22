import os,re,subprocess as S,sys
SP=os.path.dirname(os.path.abspath(__file__)); vals={}
for n in ("FOREST_QA_BOT_TOKEN","FOREST_SITE_ADMIN_TOKEN"):
    v=os.environ.get(n,"").strip()
    if v: vals[n]=v.encode()
    else: print(n,"not set here")
sec=""
for l in open(os.path.join(SP,"bak","config","com.deter.forestoverlay.cfg"),encoding="utf-8-sig"):
    l=l.strip()
    if l.startswith("["): sec=l
    m=re.match(r"([A-Za-z0-9_ ]*(?:token|key|secret|password)[A-Za-z0-9_ ]*?) *= *(.*)$",l,re.I)
    if m and not l.startswith("#"):
        v=m.group(2).strip()
        if len(v)>=16 and "://" not in v and " " not in v: vals["cfg "+sec+m.group(1)]=v.encode()
        elif re.search("token|api",m.group(1),re.I): print("cfg",sec,m.group(1),"empty" if not v else "short, not searched")
print("searching:",list(vals))
frag={n:v[len(v)//4:len(v)//4+16] for n,v in vals.items()}
p=S.Popen(["git","cat-file","--batch-all-objects","--batch"],stdout=S.PIPE,bufsize=1<<20); r=p.stdout; cnt={}; hits={n:[] for n in vals}
while 1:
    h=r.readline()
    if not h: break
    a=h.split(); 
    if len(a)<3: continue
    d=r.read(int(a[2])); r.read(1); t=a[1].decode(); cnt[t]=cnt.get(t,0)+1
    if t=="tree": continue
    for n in vals:
        if frag[n] in d: hits[n].append((a[0].decode(),t,"whole" if vals[n] in d else "part"))
print("objects read:",cnt,"git exit",p.wait())
for n,hs in hits.items():
    c=set()
    for o,t,k in hs:
        got=[o] if t!="blob" else S.run(["git","log","--all","--format=%H","--find-object="+o],capture_output=True,text=True).stdout.split()
        c|=set(got); print("  ",n,t,o[:12],k,[x[:10] for x in got])
    print(n,": objects",len(hs),"commits",len(c))
roots=[l[9:] for l in S.run(["git","worktree","list","--porcelain"],capture_output=True,text=True).stdout.splitlines() if l.startswith("worktree ")]
files=set()
for w in roots:
    if os.path.isdir(w):
        for f in S.run(["git","-C",w,"ls-files","-mo","--exclude-standard","-z"],capture_output=True).stdout.decode("utf-8","replace").split("\0"):
            if f: files.add(os.path.join(w,f))
for f in os.listdir(SP):
    if os.path.isfile(os.path.join(SP,f)): files.add(os.path.join(SP,f))
bad=0
for f in files:
    try: d=open(f,"rb").read()
    except OSError: continue
    for n in vals:
        if frag[n] in d: bad+=1; print("  uncommitted:",n,f)
print("uncommitted / untracked files checked",len(files),"in",len(roots),"checkouts, matches",bad)
