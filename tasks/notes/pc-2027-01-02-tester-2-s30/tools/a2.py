# whose the two oars are: the root of each, the raft object each one steers
for h,p_ in rafts(): show(h,p_,[(q.error or " ".join(q.lines))[-120:] for q in g.run("get %s RaftPush._oarId"%h,"get %s RaftPush._raft"%h,"get %s RaftPush._rb"%h,"get %s Transform.root"%h,"get %s RaftPush._driverPos.position"%h,errors_ok=True)])
