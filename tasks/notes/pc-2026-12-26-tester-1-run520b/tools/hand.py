import sys,glob,os,collections,importlib.util
R=r'C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\recursing-satoshi-03c973'
s=importlib.util.spec_from_file_location('ab',R+r'\scripts\all-blueprints.py');A=importlib.util.module_from_spec(s);s.loader.exec_module(A)
import re
d=sys.argv[1]; pat=re.compile(r'_PickUp\(Clone\)|_Dynamic\(Clone\)|FlareGun|Sapling.*Cut|StickHeld|PickUp',re.I)
for f in sorted(glob.glob(d+'/run-*.txt'),key=os.path.getmtime):
    n=os.path.basename(f)[4:-4]; g=d+'/replay-'+n+'.txt'
    if not os.path.exists(g): print(n,'no replay list'); continue
    run=A.things(open(f,encoding='utf-8').read()); rep=A.things(open(g,encoding='utf-8').read())
    print('==',n,len(run),len(rep))
    left=list(rep); ok=collections.Counter(); 
    for t in run:
        if not (pat.search(t.root) or pat.search(t.mesh)): continue
        c=[u for u in left if (u.sort,u.mesh,u.verts)==(t.sort,t.mesh,t.verts)]
        c.sort(key=lambda u:sum((a-b)**2 for a,b in zip(u.p,t.p)))
        if c:
            u=c[0]; dist=sum((a-b)**2 for a,b in zip(u.p,t.p))**.5
            if dist<.15: left.remove(u); ok[t.root+' '+t.mesh]+=1; continue
            print('   MOVED %.2f m'%dist,t.root,t.mesh,[round(x,2) for x in t.p],'->',u.root); left.remove(u); continue
        print('   MISSING',t.root,t.mesh,[round(x,2) for x in t.p])
    for k,v in sorted(ok.items()): print('   ok %d x %s'%(v,k))
    for u in left:
        if pat.search(u.mesh) : print('   EXTRA',u.root,u.mesh,[round(x,2) for x in u.p])
