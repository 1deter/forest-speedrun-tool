from k import *
god(); L=Log2()
rs('e2e-g-ax3',3); go_flat(); eq(80); logs(2); st('s2-own')
on=watch('e2e-g-axr'); assert on; rr('wait 0.7'); st('s2-in'); real('key',0.2,'01','0.06'); rr('wait 4'); print('on',pr_('_camOn')); st('s2-after')
logs(0); rr('wait 1.5'); st('s2-dropped')
own_lines(L,r'carried before|own game is|xception|not restored')
sheet('n2','s2-own','s2-in','s2-after','s2-dropped')
