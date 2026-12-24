import sys
for f in sys.argv[1:]:
    t=0;D={}
    for l in open("C:/ForestCopies/t70/out/"+f):
        if l[0]=="@": t=float(l.split()[1]); continue
        a=l.strip().split("|")
        if len(a)<7: continue
        k=(a[0]); D.setdefault(k,[]).append((t,a[2],int(a[5]),a[1][-40:]))
    print("==",f)
    for k,v in sorted(D.items(),key=lambda q:q[1][0][0]):
        # an object is pooled: split where it was away
        s=[[v[0]]]
        for x in v[1:]:
            (s.append([x]) if x[0]-s[-1][-1][0]>.35 else s[-1].append(x))
        for w in s:
            al=[x for x in w if x[2]>0]
            if al: print("%-34s lit %.2f-%.2f peak %3d fades from %.2f  %s -> %s  par %s"%(k,al[0][0],al[-1][0],max(x[2] for x in al),[x[0] for x in al if x[2]>=.97*max(y[2] for y in al)][-1],al[0][1],al[-1][1],al[len(al)//2][3]))
