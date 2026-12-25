from k import *
print('title',g.pos()); god(); run('call %s %s.Reload'%(e2e.PLUGIN,g.mod('practice')))
L=Log2()
for n,esc in (('s1-switch',0),('s1-esc',1)):
    rs('e2e-g-ax3',3); go_flat(); eq(80); st(n+'-own')
    watch('e2e-g-suit'); rr('wait 0.7'); st(n+'-in')
    if esc: real('key',0.2,'01','0.06'); rr('wait 4')
    else: leave()
    print('on',pr_('_camOn')); st(n+'-after')
own_lines(L,LP)
sheet('n1',*[a+b for a in('s1-switch','s1-esc') for b in('-own','-after')])
