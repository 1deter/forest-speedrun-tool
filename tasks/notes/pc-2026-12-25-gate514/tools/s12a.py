from lab import *
tag=sys.argv[1]
print('FIRST',nums(80),counters()[-60:],pieces())
mkspot('e2e-g-axe')
L=Log2()
for i in range(5):
    rr('restart e2e-g-axe','wait 3',timeout=200,errors_ok=True); print('Q%d'%(i+1),list(nums(80).values()),pieces())
print('cnt',counters())
print('\n'.join(x[:260] for x in L.since(r'(?i)LoadStep|weapon piece|numbers without|exception')))
shot(tag+'-q5')
