from k import *
god(); L=Log2()
if 'mk' in sys.argv:
    rs('e2e-g-suit',3); go_flat(); print('lighter',eq(48)); rr('wait 1'); st('c-6-made'); mkspot('e2e-g-sl')
for n,a in (('from-two','e2e-g-log2'),('from-none','e2e-g-ax3')):
    rs(a,2.5); rs('e2e-g-sl',4); st('c-6-'+n); print('   suit shown',val(rr('get %s Stats.WarmsuitModel.activeSelf'%ME,errors_ok=True)[0]),'worn',[val(x) for x in many(['get %s Inventory._equipmentSlots[%d]._itemId'%(ME,i) for i in range(5)])])
own_lines(L,r'carried before|xception|not restored|held at capture')
sheet('c-6','c-6-made','c-6-from-two','c-6-from-none')
