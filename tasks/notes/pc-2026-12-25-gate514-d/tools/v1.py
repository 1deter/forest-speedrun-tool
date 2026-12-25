from pm import *
import sys
W,H=int(sys.argv[1]),int(sys.argv[2]); alone=len(sys.argv)>3; t=time.time()
size(W,H); T='v%d%s-'%(H,'a' if alone else ''); names=[]
def pg(): return [str(val(x))[:80] for x in many(['get %s %s'%(e2e.PLUGIN,p) for p in('OverlayPlugin._host._modules[debugview]._page','OverlayPlugin._host._modules[menu]._view')])]
for i,l in enumerate(('open views world','open views run lines','open views replay')):
    page(l,T+'p%d'%i); print(l,'| command line says',[x for x in rr('get %s %s._result'%(e2e.PLUGIN,CL('commandline')),errors_ok=True)[0].lines][-1:],pg()); shot(T+'q%d'%i); names+=[T+'p%d-typed'%i,T+'q%d'%i]
rr('tab close','wait .3',errors_ok=True); sheet(T+'views',*names,w=800); print('took %.0f'%(time.time()-t))
