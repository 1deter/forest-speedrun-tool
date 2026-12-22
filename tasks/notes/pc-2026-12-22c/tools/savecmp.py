import os,hashlib,datetime as D
rd=lambda f:{l.split("|")[0]:l.strip().split("|")[1:] for l in open(f,encoding="utf-8-sig") if "|" in l}
o,i=rd("saves-outside.txt"),rd("saves-inside.txt"); B=r"C:\Users\user\AppData\Local\Temp\claude\s\102905818171\scratchpad\bak\saves"; b={}
for d,_,fs in os.walk(B):
    for f in fs: p=os.path.join(d,f); b[p[len(B):]]=[str(os.path.getsize(p)),"","",hashlib.sha256(open(p,"rb").read()).hexdigest().upper()]
print("outside",len(o),"inside",len(i),"backup",len(b))
for n,x,y in (("outside/backup",o,b),("inside/backup",i,b),("outside/inside",o,i)):
    print(n,"only first",[k for k in x if k not in y],"only second",len([k for k in y if k not in x]),"content differs",[k for k in x if k in y and x[k][3]!=y[k][3]])
print("backup-only vs outside:",sorted({k.rsplit("\\",1)[0].split("\\")[-1] for k in b if k not in o}))
for s in "12345":
    for k in sorted(o):
        if "\\Slot%s\\"%s in k: print(k.split("SinglePlayer\\")[1],"| outside",o[k][0],o[k][1],"| inside",i[k][0],i[k][1],"| same content",o[k][3]==i[k][3]==b[k][3])
