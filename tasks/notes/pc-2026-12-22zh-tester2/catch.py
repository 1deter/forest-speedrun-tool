"""catch.py <kind> <prefix> <out>: spawns one, puts it in the picked trap's trigger, reads what follows"""
import b,re,sys,subprocess
n=open("n.txt").read().strip(); P="call static:RD%s"%n; k,o=sys.argv[1:3]; ty="Fish" if k.startswith("Fish") else "animalSpawnFunctions"; fl="fishTrap" if ty=="Fish" else "rabbitTrap"; O="C:/ForestCopies/t31/out/"+o
r=" ".join(x for _,l in b.run(P+"Pb Pick trapTrigger %s 0"%fl+"",20) for x in l); print(r[:200]); at=re.search(r"at \(([^)]+)\)",r)[1].replace(" ","")
b.run(P+"Pb Full %s empty\n"%O+P+"An Spawn %s 8\nwait 0.6"%k,20)
t=b.run("type "+ty,20); h=re.search(r"(#-?\d+)  "+k,"\n".join(x for _,l in t for x in l))[1]
L=[P+"Pb RootsMark","set %s Transform.position %s"%(h,at),"wait 0.2","shot c1","wait 1.5",P+"Pb Diff %s caught"%O,P+"Pb RootsNew 60",P+"An InPool",P+"Pb Has animalSpawnFunctions any","shot c2"]
for c,r in b.run("\n".join(L),40): print(c[:60],"|"," ".join(r)[:500])
subprocess.run([sys.executable,"img.py","../out/%s.jpg"%o,"900","c1","c2"])
