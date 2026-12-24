import sys,collections
def load(p):
    T=0; D=collections.OrderedDict()
    for l in open(p,encoding='utf-8'):
        l=l.strip()
        if l.startswith('@'): T=float(l.split()[-1]); continue
        q=l.split('|')
        if len(q)<7: continue
        D.setdefault(q[0],[]).append((T,q[1],[float(v) for v in q[2].strip('()').split(',')],q[3],q[4],int(q[5]),int(q[6])))
    return D
if __name__=="__main__":
    for k,v in load(sys.argv[1]).items():
        ps=[]; 
        for r in v:
            s=r[1].split('/')[0]+'..'+r[1].split('/')[-1]
            if not ps or ps[-1][0]!=s: ps.append((s,r[0],r[3],r[4]))
        al=[r[0] for r in v if r[5]>0]
        print(k[:34],'%.1f-%.1f'%(v[0][0],v[-1][0]),'alive %.1f-%.1f'%(al[0],al[-1]) if al else 'never alive','lit',max(r[6] for r in v),ps[:4],v[0][2],v[-1][2])
