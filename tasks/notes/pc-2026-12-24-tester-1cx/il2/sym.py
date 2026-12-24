# walks each OnTriggerEnter/Stay for a collider that is Untagged, has no component asked for, a name nobody asks, a layer nobody asks:
# which statements with an effect can it still reach? unknown conditions go both ways
import re,sys
txt=re.split(r'(?m)^== ',open(sys.argv[1],encoding='utf8').read())[1:]
def ev(c,nul):
    c=c.strip()
    while c.startswith('(') and c.endswith(')'):
        d=0; ok=True
        for k,ch in enumerate(c):
            d+=(ch=='(')-(ch==')')
            if d==0 and k<len(c)-1: ok=False;break
        if not ok:break
        c=c[1:-1].strip()
    m=re.match(r'^(.*) (==|!=) (.*)$',c)
    if m:
        a,o,b=m[1].strip('( '),m[2],m[3].strip(') ')
        if re.search(r'\.(tag|name|layer)$',a) and P in a or re.search(r'\.(tag|name|layer)$',b) and P in b: return o=='!='
        for x,y in((a,b),(b,a)):
            if y=='null' and (x in nul or ('GetComponent' in x and P in x)): return o=='=='
            if y=='null' and x in(P,P+'.gameObject',P+'.transform'): return o=='!='
        return None
    if ('CompareTag' in c or 'GetComponent' in c) and P in c: return False
    if c in nul or c.split('.')[0] in nul: return False
    if c==P+'.isTrigger': return True
    return None
cnt=0;hit=0
for e in txt:
    h,*b=e.rstrip().split('\n'); _,f,meth=h.split(' ')[0],' '.join(h.split(' ')[1:-1]),h.split(' ')[-1]
    if meth.endswith('Exit'): continue
    cnt+=1; b=[x.strip() for x in b]; lab={x[:-1]:i for i,x in enumerate(b) if re.match(r'^L\w+:$',x)}
    P=PN='other'
    src=open(sys.argv[2]+'/'+f,encoding='utf8',errors='replace').read(); m=re.search(meth+r'\(Collider (\w+)\)',src); P=m[1] if m else 'other'
    st=[(0,frozenset())]; seen=set(); eff=[]
    while st:
        i,nul=st.pop()
        while i<len(b) and (i,nul) not in seen:
            seen.add((i,nul)); s=b[i]
            if s=='return': break
            m=re.match(r'^if (!?)\((.*)\) goto (L\w+)$',s)
            if m:
                v=ev(m[2],nul); 
                if v is not None and m[1]: v=not v
                if v is None: st.append((lab.get(m[3],9999),nul)); i+=1
                elif v: i=lab.get(m[3],9999)
                else: i+=1
                continue
            m=re.match(r'^goto (L\w+)$',s)
            if m: i=lab.get(m[1],9999); continue
            m=re.match(r'^(v\d+) = (.*)$',s)
            if m:
                r=m[2]; n=('GetComponent' in r and re.search(r'\b'+P+r'\b',r)) or r in nul
                nul=nul|{m[1]} if n else nul-{m[1]}; i+=1; continue
            if not re.match(r'^L\w+:$',s) and s!='return':
                eff.append((i,s))
            i+=1
    if eff: hit+=1; print('*',f[:-3],meth.replace('OnTrigger',''),'|',' ; '.join(s for _,s in sorted(set(eff)))[:200])
print(cnt,'Enter/Stay,',hit,'can do something')
