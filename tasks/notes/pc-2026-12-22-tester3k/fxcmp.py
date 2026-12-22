"""fxcmp.py live.txt replay.txt: effect values at the same run time, live 'run' time against the replay's clock"""
import re,sys
def rd(f,k):
    o=[]
    for l in open("../out/"+f):
        m=re.search(k+r" ([\d.]+).*?\| blood ([\d.]+) (\w+) frost ([\d.]+) (\w+) grey (\w+) water (\w+) lvl [\d.]+ (\S+) roll ([-\d.]+)",l)
        if m: o.append((float(m[1]),float(m[2]),float(m[4]),m[6]=="True",m[7]=="True",float(m[9]),m[3],m[5],m[8]))
    return o
A=rd(sys.argv[1],r"Running"); B=rd(sys.argv[2],"clock")
def at(L,t):
    p=None
    for x in L:
        if x[0]>t: break
        p=x
    return p
w=[0,0,0]; n=0; bad=[]
for b in B:
    a=at(A,b[0]+0.001)
    if not a or b[0]<A[0][0]: continue
    n+=1; d=(abs(a[1]-b[1]),abs(a[2]-b[2]),abs((a[5]-b[5]+180)%360-180)); w=[max(x,y) for x,y in zip(w,d)]
    if d[0]>.06 or d[1]>.06 or d[2]>6 or a[3]!=b[3] or a[4]!=b[4]: bad.append((b[0],a[1:6],b[1:6]))
print(len(A),"live",len(B),"replay",n,"compared; largest gap blood %.2f frost %.2f roll %.1f"%tuple(w)); print("apart:",*bad[:14],sep="\n  ")
for i,nm in ((3,"grey"),(4,"water")):
    for L,k in((A,"live"),(B,"replay")): print(nm,k,[x[0] for p,x in zip(L,L[1:]) if p[i]!=x[i]])
