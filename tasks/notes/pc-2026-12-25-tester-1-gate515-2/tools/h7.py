# step 7: the slot saved with two logs carried, loaded from the title the game's own way
from q import *
god(); L=Log2(); how=sys.argv[1]
if how=='save':
    h0=sha(); rs('e2e-g-log2',4); st('h7-own'); print('bag',json.dumps(items())[:80]); json.dump(items(),open('h7.json','w'))
    rr(SAVE,'wait 1.5',errors_ok=True); shot('h7-menu')
    h=re.search(r'#-?\d+','\n'.join(rr('type SaveSlotSelectionScreen 5000 all',errors_ok=True)[0].lines)).group(0)
    run('call %s SaveSlotSelectionScreen.OnSlotSelection Slot5'%h,'wait 3'); h1=sha(); print('files changed',[k for k in h1 if h0.get(k)!=h1[k]]); shot('h7-saved')
else:
    t=ctx(); e2e.to_title(t); run('call TitleSceneMain/TitleScreen TitleScreen.OnLoad','wait 1.2'); shot('h7-slots')
    rr('call TitleSceneMain/TitleScreen TitleScreen.OnSlotSelection 5',errors_ok=True); e=time.time()+70
    while not e2e.in_game(g) and time.time()<e: time.sleep(.5)
    god(); rr('wait 5',errors_ok=True); st('h7-loaded'); print('bag',idiff({k:tuple(v) for k,v in json.load(open('h7.json')).items()},items()),'ground',ground()); held(L)
