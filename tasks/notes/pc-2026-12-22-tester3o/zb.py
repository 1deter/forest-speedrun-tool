"""zb.py <spot> <first input lines ;-sep> <tag> [mid lines]: T-1347: wait 5 s, first input, pictures and sounds"""
import b,sys,os,re,quick
sp,inp,tag=sys.argv[1:4]; mid=sys.argv[4].split(";") if len(sys.argv)>4 else []
Q="call static:ForestOverlay.Game.SoundProbe "; O="C:/ForestCopies/x3/out/zb_%s_%%s.txt"%tag
for k in("wait","in"):
    if os.path.exists(O%k): os.remove(O%k)
rep=lambda k:"call static:RD542 Append ForestOverlay.Game.SoundProbe Report "+O%k
A="call static:RD542Tr Info"; pos=os.path.getsize(quick.LOG); Y="get player Transform.position"
L=["set static:Cheats GodMode true","restart "+sp,"waitidle 20",Q+"Begin","wait .4","shot %s0"%tag,Y,"anim"]+mid+["wait 2.2","shot %s1"%tag,"wait 2.2","shot %s2"%tag,Y,"anim",rep("wait"),Q+"End",Q+"Begin"]+inp.split(";")+["shot %s3"%tag,Y,"wait .08","shot %s4"%tag,Y,"anim","wait .3","shot %s5"%tag,Y,"wait 1.2","shot %s6"%tag,Y,rep("in"),Q+"End"]
an=[]
for c,r in b.run("\n".join(L),60):
    t=" / ".join(x for x in r if "__done" not in x)
    if c=="anim": an.append(t)
    elif c.startswith("get player"): print("pos",t[21:50])
    elif "rror" in t and not c.startswith(("restart","waitidle")): print(c[:60],t[:200])
print("anim same 0.4 s / 5 s:",an[0]==an[1]); open(O%"anim","w",encoding="utf-8").write("\n\n".join(an))
for k in("wait","in"): print("--",k); print("\n".join(l[:150] for l in open(O%k,encoding="utf-8").read().splitlines() if re.search(r"event:/",l) and not re.search("ambient|music|weather",l,re.I)) if os.path.exists(O%k) else "no file")
for l in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"Hold:|hold ended|xception",l): print("LOG",l[24:200])
