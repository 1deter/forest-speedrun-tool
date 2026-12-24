import sys
def rd(f):
    o=[]
    for l in open("C:/ForestCopies/t70/out/"+f):
        if l[0]=="@": o.append((float(l.split()[1]),{})); continue
        a=l.strip().split("|")
        if len(a)>6 and "Body" in a[0] and int(a[5])>0: o[-1][1][a[0][-6:]]=a[2][1:-1]+" p"+a[5]
    return o
A,B=rd(sys.argv[1]),rd(sys.argv[2]); t,e,s=map(float,sys.argv[3:6])
while t<e:
    f=lambda o:min(o,key=lambda x:abs(x[0]-t))[1]
    print("%.1f RUN"%t,f(A)," REP",f(B)); t+=s
