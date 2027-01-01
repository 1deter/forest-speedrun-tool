A="static:TheForest.Utils.Scene MutantControler.allCaveSpawns[%d]"
q=g.run(*[l for i in range(35) for l in ("get %s.transform.position"%(A%i),"get %s"%(A%i))],errors_ok=True); hs=[re.search(r"#-?\d+",str(q[2*i+1].lines)) for i in range(35)]
ks=("sleepingSpawn","amount_male_skinny","amount_female_skinny","amount_skinny_pale","amount_pale","amount_male","amount_female")
for i in range(35):
    if not hs[i]: continue
    w=g.run(*["get %s spawnMutants.%s"%(hs[i].group(0),k) for k in ks],errors_ok=True); v=[S.value(x_) if not x_.error else "E" for x_ in w]
    show(i,[round(c) for c in nums(q[2*i])],v)
