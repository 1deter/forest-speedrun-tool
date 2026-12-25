from q import *
CFG='OverlayPlugin._host._modules[inventorytools]._logsCfg.Value'; W=sys.argv[1]; t=ctx()
S8=lambda n:(st('s8-'+n),print('   stored',val(rr('call static:ForestOverlay.Game.LogStore Stored',errors_ok=True)[0]),'option',val(rr('get %s %s'%(e2e.PLUGIN,CFG),errors_ok=True)[0]),'| bag',idiff(B,items()) if B else '','| ground',len(ground())))
B=None
if W=='play':
    god(); rs('e2e-g-ax3',2.5); go_flat(); rr('set %s %s true'%(e2e.PLUGIN,CFG),'wait 1',errors_ok=True)
    rr(*['call %s Inventory.Logs.Lift'%ME,'wait 0.6']*3,errors_ok=True); S8('three'); mkspot('e2e-g-lb8'); B=items()
    rs('e2e-g-ax3',2.5); S8('none'); L=Log2(); rs('e2e-g-lb8',5); S8('restart'); held(L); L=Log2(); full('e2e-g-lb8'); S8('full'); held(L)
    json.dump(B,open('s8b.json','w')); sheet('s8-a','s8-three','s8-none','s8-restart','s8-full')
else:
    B={k:tuple(v) for k,v in json.load(open('s8b.json')).items()}
    e2e.to_title(t); shot('s8-title'); print('title, option',val(rr('get %s %s'%(e2e.PLUGIN,CFG))[0])); L=Log2(); full('e2e-g-lb8'); S8('fromtitle'); rr('wait 4'); S8('later'); held(L); sheet('s8-b','s8-title','s8-fromtitle','s8-later')
