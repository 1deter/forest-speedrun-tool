from q import *
god(); w=sys.argv[1]
if w=='base':
    rs('e2e-g-ax3',2); go_flat(); logs(2); logs(0); rr('wait 2'); print('counter check, two logs dropped by hand:',ground())
    rs('e2e-g-log2',5); st('g3-quick',False); json.dump([items(),ground()],open('g3base.json','w')); print('after a Quick load: ground',ground())
else:
    base,gb=json.load(open('g3base.json')); base={k:tuple(v) for k,v in base.items()}
    rs('e2e-g-log2' if w=='two' else 'e2e-g-ax3',2)
    if w=='swim': swim()
    L=Log2(); full('e2e-g-log2'); st('g3-'+w); print('  bag against the Quick load:',idiff(base,items()),'| ground',ground()); held(L)
