from s7c import *
rr('set static:Cheats GodMode false','set static:Cheats NoEnemies false',errors_ok=True)
for how in sys.argv[1:]:
    rr('restart e2e-g-camp','wait 2',errors_ok=True); a=full(); ask('watch e2e-g-arm')
    p=real('key',how,'01','0.06',bg=True); rr('wait 0.35','call %s %s.Enter false'%(e2e.PLUGIN,CL('commandline')),errors_ok=True); p.wait(); rr('wait 3',errors_ok=True)
    b=full(); print('esc',how,'before',a['hp'][:4],a['Stats.Armor'],a['Stats.HealthTarget'],'after',b['hp'][:4],b['Stats.Armor'],b['Stats.HealthTarget'],'hold',b['hold'],'SAME' if (a['hp'],a['Stats.HealthTarget'])==(b['hp'],b['Stats.HealthTarget']) else 'CHANGED',flush=True)
