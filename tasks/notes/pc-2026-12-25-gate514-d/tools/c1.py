from pm import *
import inspect
# the F2 menu's caps, sizes as drawn, at 1024x768 and 1920x1080
t=time.time()
def seen(tag,line=None):
    if line: page(line)
    f_=frame(tag); shot(tag); o=[]
    for r,ink in f_.texts():
        if r.text.strip().upper() in('ESC','ENTER','A','F2','TAB','SPACE','DEL','R','F','CTRL','SHIFT','X') or (r.size and float(r.size)<=11): o.append('%s %s'%(r.text.strip()[:22],r.size))
    print(tag,'smallest',min([float(r.size) for r,_ in f_.texts() if r.size] or [0]),'|',' ; '.join(sorted(set(o)))[:700],flush=True)
for W,H in ((1024,768),(1920,1080)):
    size(W,H); k='c%d-'%H
    rr('tab close','wait .2',errors_ok=True); real('key',0.1,'3c','0.06'); rr('wait .8',errors_ok=True); seen(k+'home'); 
    for n in ('updates','runs','practice','settings general'): seen(k+n.replace(' ','-'),'open '+n)
    rr('tab close',errors_ok=True)
    sheet(k+'caps',*[k+x for x in('home','updates','runs','practice')],w=960)
print('took %.0f'%(time.time()-t))
