from k import *
god(); T=sys.argv[1]; L=Log2()
SW=lambda: [str(val(x)) for x in many(['get %s FpCharacter.%s'%(ME,q) for q in('swimming','Diving','Grounded')]+['get %s FpCharacter.Sitting'%ME])]
rs('e2e-g-ax3',2.5); go_flat(); rr('call %s Inventory.StashEquipedWeapon false'%ME,'wait 3',errors_ok=True); st(T+'-4-empty')
rs('e2e-g-log2',4); st(T+'-4-from-empty')
rs('e2e-g-ax3',2.5)
for p in ((620,40.5,-150),(941.57,66.0,-636.09)):
    rr('tp %s %s %s 270'%p,'wait 3',errors_ok=True); s=SW(); print(p,'swim',s,e2e.fmt(g.pos()),flush=True)
    if s[0]=='True': break
st(T+'-4-swim'); rs('e2e-g-log2',4); print('swim',SW()); st(T+'-4-from-swim'); view()
own_lines(L,r'carried before|xception|not restored|logs \d')
sheet(T+'-4',*[T+'-4'+x for x in('-empty','-from-empty','-swim','-from-swim')])
