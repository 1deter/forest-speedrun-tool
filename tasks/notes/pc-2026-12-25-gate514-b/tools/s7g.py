from lab import *
from s7a_files import files
def alive(n):
    p0=g.pos(); rr('axis Vertical 1 0.6','wait 0.9','release all',errors_ok=True); p1=g.pos()
    a=val(rr('get %s Stats.HealthTarget'%ME)[0]); rr('call %s Stats.Hit 7 true Physical'%ME,'wait 0.3',errors_ok=True); b=val(rr('get %s Stats.HealthTarget'%ME)[0])
    print(n,'moved %.2f m'%(sum((x-y)**2 for x,y in zip(p0,p1))**.5),'health target',a,'->',b)
F=e2e.CONFIG/'savestates'/'segments'/'e2e-g-arm.fosave'; whole=F.read_bytes()
rr('restart e2e-g-ax3','wait 2.5','set static:Cheats NoEnemies true','set static:Cheats GodMode false',errors_ok=True); go_flat(); rr('wait 1'); a=snap()
try:
    F.write_bytes(whole[:200])
    for k in ('switch','esc'):
        L=Log2(); on=watch('e2e-g-arm'); rr('wait 0.6',errors_ok=True); shot('s7-bad-'+k)
        h0=val(rr('get %s Stats.HealthTarget'%ME)[0]); p0=g.pos(); rr('call %s Stats.Hit 7 true Physical'%ME,'axis Vertical 1 0.6','wait 0.7','release all',errors_ok=True); print(k,'on',on,'in replay: moved',g.pos()==p0 and 'no' or g.pos(),'health',h0,val(rr('get %s Stats.HealthTarget'%ME)[0]))
        if k=='esc': real('key',0.2,'01','0.06'); rr('wait 2')
        else: leave()
        own_lines(L,r'own game|xception|START STATE|not restored|could not|cannot|no data|Replay camera: (on|off|start|put)'); shot('s7-bad-out-'+k); print('on',pr_('_camOn')); alive(k)
        rr('tp %.2f %.2f %.2f 270'%a_pos if 0 else 'wait 0.1')
    b=snap(); print('DIFF','\n '.join(['']+diff(a,b)))
finally: F.write_bytes(whole)
rr('restart e2e-g-arm','wait 2'); print('put back: hold',f.holding(g))
sheet('C','s7-bad-switch','s7-bad-out-switch','s7-bad-esc','s7-bad-out-esc')
