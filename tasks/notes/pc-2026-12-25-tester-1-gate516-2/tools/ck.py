# ck.py <shot name> x,y ... : real clicks at 1280-wide picture coordinates, a shot after each
from lab import *
for i,a in enumerate(sys.argv[2:]):
    x,y=[float(q)*1.5 for q in a.split(',')]; real('click',0.1,int(x),int(y)); time.sleep(.5); shot('%s-%d'%(sys.argv[1],i))
if len(sys.argv)>3: sheet(sys.argv[1],*['%s-%d'%(sys.argv[1],i) for i in range(len(sys.argv)-2)],w=900)
