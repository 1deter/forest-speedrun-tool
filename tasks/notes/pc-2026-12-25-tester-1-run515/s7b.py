from q import *
T=sys.argv[1]; t=ctx(); a,_,gb=json.load(open('s7-%s.json'%T)); a={k:tuple(v) for k,v in a.items()}
e2e.to_title(t); shot('s7-%s-title'%T); L=Log2(); e2e.load_slot(t,5); god(); st('s7-%s-loaded'%T); rr('wait 5'); st('s7-%s-later'%T)
print('bag',idiff(a,items()),'| ground before',gb,'after',ground(),'pos',e2e.fmt(g.pos())); held(L); sheet('s7b-'+T,*['s7-%s-%s'%(T,x) for x in('title','loaded','later')])
