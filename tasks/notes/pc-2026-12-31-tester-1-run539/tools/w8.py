o=s.film(r,S,[(1.2,inrun,None),(6,("wait 0.1",),"end")]); show("film",{k:v["t"] for k,v in o["at"].items()},[l.split("] ",1)[-1][:300] for l in o["said"]])
g.run("wait 1"); check("after the run")
replay("w1")
full(S+"-src","w2-full"); restart("w2-restart"); replay("w2")
restart("w3-restart",p=False); had3={h for _,h,_ in loose(30)}; N3=burnkill(); C3=[k for k in drops(N3) if "Club" in N3[k]]
if C3: g.run("set %s Transform.position %.2f,%.2f,%.2f"%(C3[0],P1[0]-3,P1[1]+.15,P1[2]+2.4),"wait 1.5")
show("an own cannibal's club, not the state's",[(k,pos(k)) for k in C3],"lying",loose(30)); look("w3-before"); replay("w3"); show("own club after leaving",[(k,pos(k)) for k in C3])
