before=row()
g.run("restart e2e-r9-row","wait 2",timeout=200)
R2=row(); show("whole",len(R2),sorted(set(q[2] for q in R2)))
k=lambda q:tuple(round(v,1) for v in q[1])
A={k(q):q[3] for q in R0}; B={k(q):q[3] for q in R2}; C={k(q):q[3] for q in before}
def off(X,Y): return sum(1 for a in X if a in Y and max(abs((u-v+180)%360-180) for u,v in zip(e2e.parse_vec(X[a]),e2e.parse_vec(Y[a])))>0.2)
show("same places",A.keys()==B.keys(),"turned after hits",off(A,C),"turned after RESTART",off(A,B))
g.run("tp 43.5 83 669.5 270","wait 1"); pic("row-2")
