from g8 import *
S=startset('e2e-g-cvl'); c=live(); up=[(k,v) for k,v in c.items() if v[1]>10]; print('before',c)
b=rr('type mutantScriptSetup all max=80',errors_ok=True)[0]
hs=[(m.group(1),m.group(2)) for m in (re.match(r'\s*(#-?\d+)\s+(\S.*?)  \(',l) for l in b.lines) if m and 'mutant_male(Clone)' in m.group(2)]
for k,v in up:
    q=min(S,key=lambda s:dist((s[0],0,s[2]),(v[0],0,v[2]))); t='%.2f,%.2f,%.2f'%q
    x=rr('set %s Transform.position %s'%(k,t),'get %s Transform.position'%k,'wait 0.2','get %s Transform.position'%k,errors_ok=True); print(k,'A position alone:',[val(y) for y in x])
    base=[h for h,n in hs if dist(e2e.parse_vec(rr('get %s Transform.position'%h)[0].lines[0]),v)<3]; print('  base',base)
    x=rr('set %s mutantScriptSetup.pmSleep.FsmVariables.Vector3Variables[1].Value %s'%(base[0],t),'set %s Transform.position %s'%(k,t),'get %s Transform.position'%k,'wait 0.2','get %s Transform.position'%k,'wait 5','get %s Transform.position'%k,'get %s mutantScriptSetup.pmSleep.FsmVariables.Vector3Variables[1].Value'%base[0],'get %s mutantScriptSetup.pmSleep.ActiveStateName'%base[0],errors_ok=True); print(k,'B sleepPos and position:',[(val(y),y.error) for y in x])
