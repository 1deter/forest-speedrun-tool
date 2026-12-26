# T-2518 steps 7, 8: a cave Full load, <wait> s later a Quick RESTART of <spot>. s7n.py <spot> <wait>
from g8 import *
sid,w=sys.argv[1],float(sys.argv[2]); L=Log2(); foes(); b=rr('restart e2e-g-cvl','wait %s'%w,'restart '+sid,'wait 0.5',timeout=60,errors_ok=True); print('restarts',[x.error for x in b]); foes(); S=startset(sid); at=At(time.time()); at(1); look('+1',None,S,None); move(.2); at=At(time.time()); at(3); c=look('moved +3',None,S,None); at(10); look('moved +10',c,S,None,'s7-%s'%sid[6:]); at(16); look('moved +16',c,S,None)
logs_(L)
