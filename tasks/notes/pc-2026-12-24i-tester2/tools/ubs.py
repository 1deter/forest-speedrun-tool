import sys
def load(p):
    T=0; D={}; V=[]
    for l in open(p):
        if l[0]=='@': T=float(l.split()[1]); V.append((T,l.split(' ',2)[2].strip())); continue
        q=l.strip().split('|'); D.setdefault(q[0],{})[round(T,2)]=(q[1],q[2],float(q[3]),float(q[4]),float(q[5]))
    return D,V
if __name__=="__main__":
    fs=[load(p) for p in sys.argv[1:]]
    print("visitor",[f[1][len(f[1])//2][1] for f in fs])
    for k in("635.3,-681.4","658.1,-697.7","667.7,-691.5"):
        print(k)
        for (D,V) in fs:
            d=D.get(k,{}); o=[]; prev=None
            for T,v in sorted(d.items()):
                c=(v[0],v[1])
                if c!=prev or int(T)!=int(o[-1][0]) : o.append((T,v[0][0]+v[1][0],round(v[2]*v[3],2))); prev=c
            print("   "," ".join("%.1f:%s:%s"%x for x in o if x[2] or 1)[:900])
