from pm import *
P=e2e.PLUGIN; PM=P+' '+CL('practice')+'.'
def out(n):
    fr=frame(n); H=fr.h
    for r,k in sorted(fr.texts(),key=lambda x:(round(x[1][1]/6),x[1][0])):
        if k[1]>165*H/768 and k[1]<.9*H: print('   ',[round(z) for z in k],r.anchor,repr(r.text))
    print('  cut',M.cut(fr),'over',M.overlaps(fr))
for W,H in ((1024,768),(1920,1080)):
    size(W,H)
    for s in ('e2e-g-sp1','e2e-g-sp2'):
        page('open practice local'); rr('select '+s,'wait .2','set %s_view 0'%PM,'wait .6',errors_ok=True); print(s,W); out('t%d%s'%(W,s[-1])); shot('t%d%s'%(W,s[-1]),W if W<1300 else 1280)
    page('open views'); rr('set %s %s._page 1'%(P,CL('debugview')),'wait 1.2',errors_ok=True); shot('rl%d'%W,W if W<1300 else 1280)
    fr=frame('rl%d'%W); print('lines page cut',M.cut(fr),'over',M.overlaps(fr))
