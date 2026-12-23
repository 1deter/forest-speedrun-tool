import os,re
S=r"C:\Users\user\AppData\Local\Temp\claude\s\340040220400\scratchpad"; G=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest"; D=S+r"\t\dll\dev"
fs=[os.path.join("tools",f) for f in os.listdir("tools")]+["rprobe/R.cs","rprobe/Probe.csproj"]
for f in fs:
    if not os.path.isfile(f): continue
    b=open(f,"rb").read()
    try: t=b.decode("utf-8")
    except UnicodeDecodeError: continue
    o=t; prj=f.endswith(("csproj","ldr.py"))
    for sl in ("\\","/"):
        q=lambda p:p.replace("\\",sl)
        t=t.replace(q(r"C:\ForestCopies\t44"),q(S+r"\t44"))
        if prj: t=t.replace(q(r"C:\ForestCopies\2\BepInEx\plugins"),q(D))
        t=t.replace(q(r"C:\ForestCopies\2"),q(G))
    if f.endswith("b.py"): t=t.replace('os.environ["QGAME"]="2"','os.environ["QGAME"]="1"')
    t=t.replace("gracious-chaplygin-376826","modest-mayer-cdf437")
    if t!=o: open(f,"wb").write(t.encode("utf-8"))
