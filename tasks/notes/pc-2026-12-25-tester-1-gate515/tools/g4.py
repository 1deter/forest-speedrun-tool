from q import *
god(); rs('e2e-g-sl',4); b=items(); st('g4-quick',False)
def more(): print('   suit shown',val(rr('get %s Stats.WarmsuitModel.activeSelf'%ME,errors_ok=True)[0]),'worn',[val(x) for x in many(['get %s Inventory._equipmentSlots[%d]._itemId'%(ME,i) for i in range(5)])],'lighter lit',[ (x.error or ' '.join(x.lines))[:160] for x in many(['get %s Inventory.DefaultLight._itemId'%ME,'type LighterControler all max=3','type FirelightControl all max=3'])])
more(); rs('e2e-g-ax3',2); L=Log2(); full('e2e-g-sl'); st('g4-full'); more(); print('  bag against the Quick load:',idiff(b,items()),'| ground',ground()); held(L)
