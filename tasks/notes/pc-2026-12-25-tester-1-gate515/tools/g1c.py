from q import *
god(); rs('e2e-g-ax3',2); swim(); L=Log2()
rr('restart e2e-g-fm2',errors_ok=True); e=time.time()+15
while not f.holding(g) and time.time()<e: time.sleep(.1)
print('holding',f.holding(g)); st('g1c-wait'); T='OverlayPlugin._host._modules[practicerun]'
rr('wait 3',errors_ok=True); print('still holding after 3 s more',f.holding(g)); st('g1c-wait2',False)
p=g.pos(); L2=L.since(r'e2e-g-fm2|first.move|[Rr]un .*start|WAITING|started'); [print('  LOG',re.sub(r'^\[[^]]*\] *','',x)[:260]) for x in L2 if 'Bridge #' not in x]
L=Log2(); rr('axis Vertical 1 1.0','wait 1.5','release all',errors_ok=True); print('moved',e2e.fmt(p),e2e.fmt(g.pos()),'holding',f.holding(g)); st('g1c-walk')
for x in L.since(r'fm2|[Rr]un |first.input|logs'):
    if 'Bridge #' not in x: print('  LOG',re.sub(r'^\[[^]]*\] *','',x)[:260])
rr('release all','tab close',errors_ok=True); sheet('g1c','g1c-wait','g1c-walk')
