# the replay of step 1: lists against the run, first person, FREE CAM from behind, a jump back
MK=r.mark(); S.show(r,A1); TA={k:v["t"] for k,v in OA["lists"].items()}
b.same(r,OA,["bare","carried","blue","blue5","sticks"],"reinforcement",base=None); ps=[]
def rp(n,t): g.run(*S.stand(r,t)); r.shot(n); return n
for n in ("carried","blue","sticks"): ps+=["run-"+n,rp("fp-"+n,TA[n])]
ps+=[rp("fp-back",TA["blue5"]),rp("fp-before",TA["carried"]-20)]
grid("p1",ps)
