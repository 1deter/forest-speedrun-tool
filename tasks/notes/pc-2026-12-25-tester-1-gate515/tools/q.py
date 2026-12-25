from k import *
def items():
    n=int(val(rr('get %s Inventory._possessedItems.Count'%ME)[0])); c=[val(x) for x in many(['get %s Inventory._possessedItems[%d].%s'%(ME,i,q) for i in range(n) for q in('_itemId','_amount','_maxAmountBonus')])]
    return {c[i*3]:(c[i*3+1],c[i*3+2]) for i in range(n) if (c[i*3+1],c[i*3+2])!=('0','0')}
def ground(r=10):
    b=rr('find Log(Clone) %d max=40'%r,errors_ok=True)[0]
    return sorted(re.sub(r'^\s*#-?\d+\s+','',l)[:90] for l in b.lines if '#' in l)
def idiff(a,b): return ['%s %s->%s'%(i,a.get(i),b.get(i)) for i in sorted(set(a)|set(b),key=str) if a.get(i)!=b.get(i)] or 'same'
def swim(depth=40.5):
    rr('tp 620 %s -150 270'%depth,'wait 3',errors_ok=True); print('  swimming',[str(val(x)) for x in many(['get %s FpCharacter.%s'%(ME,q) for q in('swimming','Diving')])],e2e.fmt(g.pos()),flush=True)
def held(L):
    for x in L.since(r'\blogs? \d|held at|xception|not restored|after [\d.]+ s'):
        if 'Bridge #' not in x: print('  LOG',re.sub(r'^\[[^]]*\] *','',x)[:420])
def full(sid):
    b=rr('restore %s-src load'%sid,'wait 5',timeout=60,errors_ok=True); print('Full',sid,(b[0].error or b[0].lines[-1:]),flush=True); god()
