from gr0 import *
tag="can"; O="C:/Users/user/AppData/Local/Temp/claude/s/340040220400/scratchpad/t44/out/"; sp=re.sub(r"^\D*","",O); LF=O+"cl.txt"; CF=O+"cc.txt"
for h in built(): q(["destroy "+h])
for f in (LF,CF): open(f,"w").close()
say(["set static:Cheats GodMode true","set static:Cheats NoEnemies false","set static:TheForestAtmosphere Instance.TimeOfDay 30","restart "+S,"waitidle 20","~Kd Spawn amount_male=3,amount_female=1 652 -683","wait 3","~Tr WakeAll 75","wait 1"],w=160)
def sk(f,p,k): return ["~Q Skin zz=%d %s"%(k,f),"~Q Skin %s %s"%(p,f)]
r=Script(tag,S); r.L=[l for l in r.L]
for i,(z,y) in enumerate([(-690,0),(-690,20)]): r.do("tp 650 95.3 %d %d 5"%(z,y)); r.shot("before hit %d"%i,.7); r.do("~Q Skin mutant_ "+LF,"echo x")
for i in range(3): r.do("~ Hurt activeCannibals 0 8","wait .5")
for i in range(3): r.do("tp 650 95.3 -688 %d 5"%(-15+15*i)); r.shot("after hit %d"%i,.6); r.do("~Q Skin mutant_ "+LF)
r.go(w=130)
