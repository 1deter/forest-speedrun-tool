import subprocess,sys,glob,re,os
R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"
for d in sys.argv[1:]:
    p=glob.glob(R+"\\"+d+"\\*.fpk")[-1]; o="../un/"+d+".txt"; pass
    l=open(o,encoding="utf-8",errors="replace").read().splitlines(); K={}
    for z in l:
        q=re.match(r"(x[a-z])\|(\d+)\|",z)
        if q: K.setdefault(q.group(2),{}).setdefault(q.group(1),[]).append(z)
    print("==",d,len(l))
    for z in l:
        if z.startswith("x|") and "lb_" in z:
            i=z.split("|")[1]; k=K.get(i,{}); print("  ",z[:110],{a:len(b) for a,b in k.items()},(k.get("xp") or k.get("xk") or [""])[0][:130],[e[:60] for e in k.get("xe",[])][-1:])
