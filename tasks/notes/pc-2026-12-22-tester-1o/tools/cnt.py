from ax import *
def cn(l):
    n=int(re.search(r"Count = (\d+)",R(["get %s.Count"%AC])).group(1)); me=[float(v) for v in P().strip("()").split(",")]; ps=poss(n); print(l,"count",n,"within 100 m",sum(1 for x in ps if math.dist(x,me)<100),flush=True)
cn("now")
for i in range(2):
    R(["restart zzt119w"]); t=time.time()
    for w in (.5,2,4,7): time.sleep(max(0,w-(time.time()-t))); cn("plain restart %d +%.0f"%(i,time.time()-t))
