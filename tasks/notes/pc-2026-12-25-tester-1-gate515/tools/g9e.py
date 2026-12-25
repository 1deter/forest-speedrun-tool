from q import *
god(); H='call %s Stats.Hit 10 true 0'%ME
def hp(): return val(rr('get %s Stats.Health'%ME)[0])
def hit(n):
    a=hp(); b=rr(H,'wait 0.6',errors_ok=True)[0]; print('%-34s health %s -> %s %s'%(n,a,hp(),b.error or ''),flush=True)
rs('e2e-g-ax3',2); rr('set static:Cheats GodMode false'); hit('own game, before')
for sid in ('e2e-g-suit',):
    rs('e2e-g-ax3',2); rr('set static:Cheats GodMode false'); L=Log2(); print('watch',watch(sid)); print('god',val(rr('get static:Cheats GodMode')[0])); hit(sid+': in the replay')
    real('key',0.1,'01','0.06'); rr('wait 3'); print('on',pr_('_camOn')); hit(sid+': 3 s after its end'); hit(sid+': again'); st('dmg-'+sid)
    for x in L.since(r'unharm|harm|xception|own game is'):
        if 'Bridge #' not in x: print('  LOG',re.sub(r'^\[[^]]*\] *','',x)[:200])
god()
CLN=CL('commandline')
rs('e2e-g-ax3',2); rr('set static:Cheats GodMode false'); ask('watch e2e-g-ld2'); p=real('key',2.5,'01','0.06',bg=True)
rr('call %s %s.Enter false'%(e2e.PLUGIN,CLN),errors_ok=True); p.wait(); rr('wait 5',timeout=40,errors_ok=True); print('on',pr_('_camOn')); hit('ESC in the load, 5 s later'); god()
