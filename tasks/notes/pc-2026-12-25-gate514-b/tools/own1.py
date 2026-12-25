from lab import *
C='call %s '%ME
G=['set static:Cheats GodMode true','set static:Cheats NoEnemies true']
rr(*G,'restart e2e-g-ax3','wait 2.5',*G,errors_ok=True); go_flat(); print(e2e.fmt(g.pos()),loghands())
if loghands()[2]=='True': logs(2) if 0 else None
rr(C+'Inventory.UnequipItemAtSlot 4 false true false','wait 1',*[C+'Stats.AddArmorVisible Bone']*3,C+'Stats.HitArmor 23',C+'Inventory.SetMaxAmountBonus 53 7',C+'Inventory.AddItem 53 12 true false null','set %s Stats.BatteryCharge 61'%ME,errors_ok=True)
eq(143)
quick(2,80)
rr('set player Transform.position 620.8,95.6,-707.2','wait 2',errors_ok=True)
h=re.search(r'(#-?\d+)\s+\S*High',' '.join(rr('type TreeHealth 20 max=5')[0].lines)); print('tree',h and h[1])
rr('call %s TreeHealth.Hit'%h[1],'wait 0.8'); c=re.search(r'(#-?\d+)\s+\S*Cut',' '.join(rr('type TreeHealth 14 max=5')[0].lines))
rr(*['call %s TreeHealth.Hit'%c[1]]*4,'wait 4',errors_ok=True)
rr('tp 650 95.15 -693 270','wait 1')
w=re.search(r'returned (#-?\d+)',' '.join(rr('call static:UnityEngine.Object Instantiate #35956')[0].lines))[1]
rr('set %s Transform.position 645.5,95.3,-690.5'%w,'wait 1',errors_ok=True)
p=[re.match(r'\s*(#-?\d+)',l)[1] for l in rr('type SelectPageNumber all max=600')[0].lines if 'Info_NotesPage2/' in l][0]; rr('call %s SelectPageNumber.OnClick'%p)
print(eq(88)); rr('wait 1'); print(loghands(),e2e.fmt(g.pos()))
mkspot('e2e-g-own1'); shot('own1-made')
