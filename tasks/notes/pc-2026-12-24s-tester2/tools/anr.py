import sys,re,math
for f in sys.argv[1:]:
    S=[];A={}
    for l in open("C:/ForestCopies/t70/out/%s.an"%f):
        if l[0]=="S": S.append(l.strip()); continue
        q=l.split(); A.setdefault((q[1],q[2]),[]).append((len(S)-1,q[3:]))
    print("==",f,len(S),"samples;",S[0],"|",S[-1])
    for (i,n),v in sorted(A.items(),key=lambda x:x[0][1]):
        p=[tuple(map(float,q[0].split(","))) for _,q in v]; path=sum(math.dist(a,b) for a,b in zip(p,p[1:])); 
        an=["".join(x[2:] for x in q if x.startswith("an") and not x.startswith("ang")) for _,q in v]; ang=[float(next(x[3:] for x in q if x.startswith("ang"))) for _,q in v]
        beh=[k for k,a in enumerate(ang) if abs(a)>90]; nn=[next((x for x in q if re.match(r"n-?\d",x)),"") for _,q in v]
        still=sum(1 for a,b,c,d in zip(nn,nn[1:],p,p[1:]) if a==b and math.dist(c,d)<.05)
        print("  %-22s %3d of %d (last %d) path %5.1f m, behind %d, vis %d, animator off %d (behind %d), frozen steps %d, cull %s"%(n[:20],len(v),len(S),v[-1][0],path,len(beh),sum("vis1" in q for _,q in v),an.count("0"),sum(an[k]=="0" for k in beh),still,set(x for _,q in v for x in q if x.startswith("Cull") or x.startswith("Always"))))
