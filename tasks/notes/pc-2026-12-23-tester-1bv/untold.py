from ed import F
s=open(F,encoding="utf-8",newline="").read().split("\n"); n=[]
for l in s:
    c="\r" if l.endswith("\r") else ""; a=l.rstrip("\r").split("\t")
    if len(a)>10 and a[1]=="standin12": a[10]="0"; l="\t".join(a)+c
    n.append(l)
open(F,"w",encoding="utf-8",newline="").write("\n".join(n)); print("untold")
