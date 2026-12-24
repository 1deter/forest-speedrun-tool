# every OnTriggerEnter/Stay/Exit body; classify those that name no tag/layer/component/name check of the collider
import re,sys,os,glob
R=sys.argv[1]; out=open(sys.argv[2],'w',encoding='utf8'); un=[]; n=0
rx=re.compile(r'^  \S.*void (OnTrigger(?:Enter|Stay|Exit))\((?:Collider (\w+))?')
chk=re.compile(r'CompareTag|\.tag\b|\.layer\b|GetComponent|\.name\b|isTrigger|IsChildOf|attachedRigidbody|LocalPlayer|TryGet')
for f in sorted(glob.glob(R+'/**/*.cs',recursive=True)):
    L=open(f,encoding='utf8',errors='replace').read().split('\n'); i=0
    while i<len(L):
        m=rx.match(L[i])
        if m:
            j=i+1
            while j<len(L) and L[j].startswith('    '): j+=1
            b=[x for x in L[i+1:j]]; t='\n'.join(b); n+=1
            k='checked' if chk.search(t) else 'UNCHECKED'
            out.write('== %s %s %s\n%s\n'%(k,os.path.relpath(f,R),m[1],t))
            if k!='checked': un.append((os.path.relpath(f,R)[:-3],m[1],len(b),' ; '.join(x.strip() for x in b)[:230]))
            i=j
        else: i+=1
print(n,'methods',len(un),'without a check')
for u in un: print(*u)
