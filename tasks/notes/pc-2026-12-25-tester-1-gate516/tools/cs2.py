from c3 import *
A='amount_male_skinny amount_female_skinny amount_skinny_pale amount_male amount_female amount_pale amount_armsy amount_vags amount_baby amount_fat'.split()
N=87; H=[re.search(r'#-?\d+',' '.join(x.lines) or '#0') for x in many(['get %s MutantControler.allCaveSpawnsGo[%d]'%(W,i) for i in range(N)])]; H=[h.group(0) if h else '#0' for h in H]
b=many(['get %s spawnMutants.%s'%(H[i],a) for i in range(N) for a in A]+['get %s Transform.position'%H[i] for i in range(N)])
v=[val(x) for x in b[:N*len(A)]]
print('errors',sum(str(x).startswith('!') for x in v),v[0])
for i in range(N):
    r=v[i*len(A):i*len(A)+len(A)]; n={a[7:]:x for a,x in zip(A,r) if str(x) not in('0','None') and not str(x).startswith('!')}
    if n: print(i,b[N*len(A)+i].lines[:1],n)
