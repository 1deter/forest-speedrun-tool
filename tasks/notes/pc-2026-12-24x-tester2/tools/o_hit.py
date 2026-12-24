from o_en import *
"""o_hit.py <hits> <seconds>: a cannibal made aggressive, put in front, waits for the hits"""
def mad(h,x,y,z):
    b="set #%s mutantDayCycle."%h
    return [b+"aggression 10",b+"fear 0",b+"fsmAggresion.Value 10",b+"fsmFear.Value 0"]
def near():
    for l in R("type mutantDayCycle 400 max=3")[0].lines:
        x=re.match(r"#(-?\d+)\s+(\S+).*?([\d.]+) m",l)
        if x: return x.group(1),float(x.group(3))
    return None,None
def fight(want,secs,x=650,z=-701,hp=100):
    m=t.log.mark(); h,d=near()
    if h is None: enemy(x,96.5,z+4); R("wait 1.5"); h,d=near()
    e=time.time()+secs; n=0; gone=0; moved=0; hist=[]
    while time.time()<e and n<want:
        root=h
        r=R("wait .15",*mad(h,0,0,0),"get player PlayerStats.Health"); hist.append(r[-1].lines)
        for b in r:
            if b.error and "mad" not in hist: print(b.cmd,b.error[:120]); hist.append("mad")
        k=len(re.findall(r"hit-by-enemy \(",t.log.since(m)))
        if k>n: n=k; print("hit",n,round(time.time()-e+secs,1),r[-1].lines); R("shot h%d"%min(n,2))
        q,d=near()
        if q is None:
            gone+=1; print('gone',gone)
            if gone>4: break
            enemy(x,96.5,z+3); R('wait .5'); q,d=near()
            if q is None: continue
        h=q
        if d and d>8 and time.time()-moved>3: moved=time.time(); print("bring",d); bring(h,x,z+3)
    return n
def bring(h,x,z):
    p=R("type mutantFamilyFunctions 400 max=1")[0].lines; g=re.match(r"#(-?\d+)",p[0]).group(1)
    y=float(re.search(r"\(([-\d.]+), ([-\d.]+)",str(R("get player Transform.position")[0].lines)).group(2))
    for b in R("set #%s Transform.position %s,%s,%s"%(g,x,y+.3,z)): b.error and print(b.error)
if __name__=="__main__":
    R(probe("Stand",642,-683,0)); n=fight(int(ARG[0]),float(ARG[1]),642,-683); print("hits",n,near()); R("shot e1"); sheet(["e1"]+["h1","h2"][:n],3)
