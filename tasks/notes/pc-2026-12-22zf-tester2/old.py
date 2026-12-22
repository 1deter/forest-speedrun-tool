import b,subprocess,sys
R="C:/ForestCopies/2/BepInEx/config/ForestOverlay/runs/"; P="call static:RD401"; n=[]
A=[("s-1dbcd6fe2e68","20261220_190317_6.170.run","1281.83 -70.07 607.93 252 25"),("s-82bcc808d1c3","20261220_181837_11.234.run","")]
L=["setting views.lines.behind FAINT","call static:RD401 Me","restart s-29a000000001","waitidle 20"]
for i,(s,f,tp) in enumerate(A[:int(sys.argv[1]) if len(sys.argv)>1 else 2]):
    L+=["restart "+s,"waitidle 20","wait 1.5",P+"Li Lines",P+"Li Line ref C:/ForestCopies/t29/out/oldrun%d.txt"%i,"shot x%dL"%i,"wait 0.3",P+"Rep Watch "+R+s+"/"+f+" "+s,"wait 1.5",P+"Li Line ref C:/ForestCopies/t29/out/oldrep%d.txt"%i]
    n.append("x%dL"%i)
    for v,t in (("Chase",2),("Chase",4),("Top",3)): k="x%d%s%d"%(i,v[0],t); L+=[P+"Rep At %s %s 100"%(t,v),"wait 0.6","shot "+k,"wait 0.3"]; n.append(k)
    L+=[P+"Rep Stop","wait 0.5"]
for c,r in b.run("\n".join(L),75):
    t=" ".join(r)
    if "Watch" in c or "Li " in c or "rror" in t: print(c[-55:],"|",t.split("returned")[-1][:330])
subprocess.run([sys.executable,"img.py","../out/oldrep.jpg","960"]+n)
