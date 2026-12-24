import sys; sys.argv[1:]=["b"]
from b27 import *
from b1 import errs,H
import ob
"""zz7r.py: a spot run standing before a lit fire, with recorded animals near (a run, so it records its animals)"""
F="call static:Fp4 "; X,FZ=650,-684.5; SY=FZ-4.5
e2e.to_title(t); e2e.load_slot(t,5)
with Session("f7",["Fire"]) as S:
    T=S.T; T.spread(); layout(T,{"f1":"Fire"}); A=H("TheForestAtmosphere"); ob.dlls(); G.run("set %s TheForestAtmosphere.TimeOfDay 80"%A,"set static:Cheats NoEnemies true",errors_ok=True)
    ob.put("Fire",X,FZ,4,4.5,True,3); h=re.search(r"#-?\d+",[l for l in G.run("type Fire2 30 max=30")[0].lines if "650" in l][0]).group(0)
    T.spot(); R=Rec(S,None); m=t.log.mark(); R.begin(); R.do(probe("Stand",X,SY,0),"wait .4")
    for n,k,x in (("r","rabbitGo",X-2),("l","lizardGo",X+2)): print(said(G.run(F+"Animal %s %s %s %s"%(n,k,x,SY-5),errors_ok=True)[0])[:80])
    for k,x in (("rabbitGo",X-1.5),("lizardGo",X+1.5)):
        a=re.search(r"#-?\d+",G.run("find %s 5000 all max=1"%k)[0].lines[0]).group(0); print(k,G.run("set %s Rigidbody.velocity 0,0,0"%a,"set %s Transform.position %s,93.6,%s"%(a,x,SY+2.5),"wait .3","get %s Transform.position"%a,errors_ok=True)[-1].lines)
    R.do("call %s Fire2.Action_LightFire"%h,"wait 3"); R.look("lit",X,FZ,4); R.do("wait 5",timeout=30); R.look("lit2",X,FZ,4); R.finish(); open("last.txt","w").write(str(S.f))
    print("\n".join(l[25:220] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("actors|animals|xception|finished|Fire",l))[-1500:])
print(open("last.txt").read())
