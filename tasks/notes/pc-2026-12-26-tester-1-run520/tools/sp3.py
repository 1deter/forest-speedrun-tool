# who holds a lifted cave sleeper: at +10 s of the watch, then after its 20 s
from g9in import *
S=startset('e2e-g-cvl'); foes(); rs('e2e-g-cvl',1); foes(); move(.2); at=At(time.time())
def bases(up):
    b=rr('type mutantScriptSetup all max=80',errors_ok=True)[0]; out={}
    hs=[m.group(1) for m in (re.match(r'\s*(#-?\d+)\s+(\S.*?)  \(',l) for l in b.lines) if m and 'mutant_male(Clone)' in m.group(2)]
    ps=[e2e.parse_vec(' '.join(x.lines)) for x in many(['get %s Transform.position'%h for h in hs])]
    for k,v in up: out[k]=min(zip(hs,ps),key=lambda q:dist((q[1][0],0,q[1][2]),(v[0],0,v[2])))[0]
    return out
P='mutantScriptSetup.pmSleep.'; V=P+'FsmVariables.Vector3Variables[1].Value'
def ys(b): return [val(x) for x in b]
def test(tag):
    c=live(); up=[(k,v) for k,v in c.items() if v[1]>10]; print(tag,c); B=bases(up)
    for n,(k,v) in enumerate(up):
        q=min(S,key=lambda s:dist((s[0],0,s[2]),(v[0],0,v[2]))); t='%.2f,%.2f,%.2f'%q; G='get %s Transform.position'%k
        print(' ',k,'state, sleepPos',ys(rr('get %s %sActiveStateName'%(B[k],P),'get %s %s'%(B[k],V),errors_ok=True)))
        print('   frames, nothing done:',ys(rr(G,G,G,G)))
        print('   position set, then frames:',ys(rr('set %s Transform.position %s'%(k,t),G,G,G,'wait 0.3',G,errors_ok=True)))
        if n==0: print('   sleepPos set too:',ys(rr('set %s %s %s'%(B[k],V,t),'set %s Transform.position %s'%(k,t),G,G,'wait 0.3',G,'wait 1',G,errors_ok=True)))
at(9); test('at +9 s'); at(24); test('at +24 s'); L=None
