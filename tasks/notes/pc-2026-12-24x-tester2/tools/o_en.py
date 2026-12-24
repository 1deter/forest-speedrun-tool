from ob import *
def handle(b): 
    x=re.search(r"#\d+",str(b.lines)); return x.group(0) if x else None
def enemy(x,y,z):
    h=handle(R("call static:UnityEngine.Resources Load instantMutantSpawner")[0])
    r=R("set %s spawnMutants.amount_male 1"%h,"set %s Transform.position %s,%s,%s"%(h,x,y,z),"call static:UnityEngine.Object Instantiate %s"%h,"set %s spawnMutants.amount_male 0"%h)
    for b in r: print((b.lines or [b.error])[0][:160],b.error or "")
if __name__=="__main__":
    m=t.log.mark(); R(probe("Stand",650,-701,0)); enemy(650,96.5,-697)
    e=time.time()+40; n=0
    while time.time()<e and n<2:
        R("wait .3"); h=len(re.findall(r"hit-by-enemy \(",t.log.since(m)))
        if h>n: n=h; print("hit",n,R("get player PlayerStats.Health")[0].lines); R("set player PlayerStats.Health 100")
    print(R("type mutantAI 60 max=5")[0].lines); R("shot e1"); sheet(["e1"],1)
