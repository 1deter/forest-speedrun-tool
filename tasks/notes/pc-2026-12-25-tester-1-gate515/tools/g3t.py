from q import *
base,gb=json.load(open('g3base.json')); base={k:tuple(v) for k,v in base.items()}
t=ctx(); e2e.to_title(t); shot('g3-title0'); print(g.status().get('scene')); L=Log2(); full('e2e-g-log2'); st('g3-title'); print('  bag:',idiff(base,items()),'| ground',ground()); held(L)
