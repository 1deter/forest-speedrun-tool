from q import *
god(); rs('e2e-g-log2',5); st('g1-land'); base=items(); gb=ground(); print('bag kinds',len(base),'ground',len(gb))
for i in range(3):
    rs('e2e-g-ax3',2); swim(); L=Log2(); rs('e2e-g-log2',5); st('g1-swim%d'%i,i<2); print('  bag against the land restart:',idiff(base,items()),'| ground',len(ground())); held(L)
