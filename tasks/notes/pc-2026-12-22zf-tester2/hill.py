"""hill.py: lines, dots and tags behind the meadow's crest (Hidden, Faint); then two recordings made 2026-12-20 on the old build, in both"""
import b,subprocess,sys
P="call static:RD401"; B="setting views.lines.behind "
L=["select s-29a000000001","restart s-29a000000001","waitidle 20","wait 1.5","tp 650 80 -615 180 -12","wait 2","player",P+"Li Lines"]
n=[]
def sh(k):
    for v in ("HIDDEN","FAINT"): L.extend([B+v,"wait 0.5","shot %s%s"%(k,v[0]),"wait 0.3"]); n.append(k+v[0])
sh("hA"); L+=["tp 650 96 -640 180 0","wait 1.5"]; sh("hB")
L+=["select s-1dbcd6fe2e68","tp 1281.83 -70.07 607.93 252.66 10","wait 3","player",P+"Li Lines",P+"Li Line ref C:/ForestCopies/t29/out/oldL1.txt"]; sh("oA")
L+=["select s-82bcc808d1c3","tp -438.67 -417.18 1114.68 267 10","wait 4","player",P+"Li Lines",P+"Li Line ref C:/ForestCopies/t29/out/oldLab.txt"]; sh("oB")
for c,r in b.run("\n".join(L),75):
    t=" ".join(r)
    if "Li " in c or c=="player" or "rror" in t: print(c[-45:],"|",t.split("returned")[-1][:330])
subprocess.run([sys.executable,"img.py","../out/hill.jpg","960"]+n)
