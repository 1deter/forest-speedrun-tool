F=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\speedrun-sent.txt"
s=open(F,encoding="utf-8",newline="").read().split("\n"); n=[]
for l in s:
    c="\r" if l.endswith("\r") else ""; a=l.rstrip("\r").split("\t")
    if len(a)>10 and a[1]=="standin1": a[10]="0"; l="\t".join(a)+c
    n.append(l)
open(F,"w",encoding="utf-8",newline="").write("\n".join(n)); print("untold")
