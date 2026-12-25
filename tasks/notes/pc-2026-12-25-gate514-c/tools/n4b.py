from k import *
god(); T=sys.argv[1]
for k in range(2):
    rs('e2e-g-ax3',2.5); rr('tp 620 40.5 -150 270','wait 3',errors_ok=True); L=Log2(); print('swimming',val(rr('get %s FpCharacter.swimming'%ME)[0])); rs('e2e-g-log2',4); st(T+'-4-swim%d'%k,k==0)
    for x in L.since(r"e2e-g-log2|LoadStep|[Ll]og"):
        if 'Bridge #' not in x and re.search(r'\blogs?\b|held at',x): print('  LOG',x[:420])
