from q import *
rr('set static:Cheats GodMode true','set static:Cheats NoEnemies false',errors_ok=True); w=sys.argv[1]; CFG=RUN+'._ownGameCfg.Value'; CLN=CL('commandline')
rs('e2e-g-log2' if w=='two' else 'e2e-g-ax3',3); st(w+'-own',False); b0=items()
off=w.startswith('off'); 
if off: rr('set %s %s false'%(e2e.PLUGIN,CFG)); print('setting',val(rr('get %s %s'%(e2e.PLUGIN,CFG))[0]))
L=Log2()
try:
    if w=='offload' or w=='onload':
        ask('watch e2e-g-ld2'); d=float(sys.argv[2]); p=real('key',d,'01','0.06',bg=True)
        rr('call %s %s.Enter false'%(e2e.PLUGIN,CLN),errors_ok=True); p.wait(); rr('wait 1',timeout=40,errors_ok=True); print('on',pr_('_camOn')); st(w+'-1s',False)
    else:
        rr('axis Vertical 1 0.15','wait 0.3','release all',errors_ok=True); print('watch on',watch('e2e-g-ld2'))
        if w!='offstart': st(w+'-in')
        real('key',0.1,'01','0.06'); rr('wait 0.7',timeout=40); print('on',pr_('_camOn')); st(w+'-1s',False)
    rr('wait 5'); print('on',pr_('_camOn')); st(w+'-after'); print('  bag:',idiff(b0,items()),'| ground',ground(),e2e.fmt(g.pos()))
finally:
    if off: rr('set %s %s true'%(e2e.PLUGIN,CFG)); print('setting',val(rr('get %s %s'%(e2e.PLUGIN,CFG))[0]))
for x in L.since(r'held the player|enemies|SetupHold|cancelled|Replay camera|logs \d|xception|not restored|own game|in game after|Watch'):
    if 'Bridge #' not in x: print('  LOG',re.sub(r'^\[[^]]*\] *','',x)[:230])
