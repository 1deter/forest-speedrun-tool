from sl import *
f=lambda t:print(t,val(rr('get static:PlayerPreferences RealisticPlayerDamage')[0]))
f('at the title')
for p in M.TABS: page(p); f(p)
a=json.load(open('sl/start.json')); n=int(g.get(O,'Count')); b=many(['call %s Index %d'%(O,i) for i in range(n)]); N=many(['call %s Name %d'%(O,i) for i in range(n)])
print(n,[(i,rv(N[i]),a.get('r:%d'%i),rv(b[i])) for i in range(n) if a.get('r:%d'%i)!=rv(b[i])] or 'every row as at the start'); s=state(); print([x for x in ch(a,s) if x[0]=='s'])
print([(rv(N[i]),rv(b[i])) for i in range(n) if re.search('pvp|damage|realis|destr',rv(N[i]),re.I)])
M.shut(R)
