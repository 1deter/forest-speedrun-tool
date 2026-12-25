import sys,re,time,json,contextlib
sys.path.insert(0,r'C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\vigilant-greider-12a3b7\scripts')
import e2e
e2e.SLOT=5
g=e2e.Game()
ME="static:TheForest.Utils.LocalPlayer"
def run(*l,**k):
    k.setdefault('errors_ok',True)
    for b in g.run(*l,**k):
        print('>',b.cmd,'|',' / '.join(b.lines)[:1500], ('ERR '+str(b.error)) if b.error else '')
rr=g.run
def many(lines,**k):
    out=[]
    for i in range(0,len(lines),120): out+=rr(*lines[i:i+120],errors_ok=True,**k)
    return out
views=json.load(open(r'C:\Users\user\AppData\Local\Temp\claude\s\013884840735\scratchpad\views.json')) if __import__('os').path.exists(r'C:\Users\user\AppData\Local\Temp\claude\s\013884840735\scratchpad\views.json') else {}
COG='Inventory._craftingCog'
NUM=['weaponDamage','weaponSpeed','smashDamage','tiredSpeed','staminaDrain','blockStaminaDrain','baseWeaponDamage','baseWeaponSpeed','animSpeed','damageAmount']
def val(b):
    return '!'+str(b.error)[:60] if b.error else (e2e.parse_value(b.lines[0]) if b.lines else None)
def nums(item):
    v='Inventory._itemViews[%d]._heldWeaponInfo.'%views[str(item)][0]
    return dict(zip(NUM,[val(b) for b in many(['get %s %s%s'%(ME,v,n) for n in NUM])]))
def counters():
    # through a save form: dictionary text
    b=rr('get %s Inventory.ItemsUpgradeCounters'%ME,errors_ok=True)[0]; return ' '.join(x.strip() for x in b.lines)[-300:]
def pieces():
    """receivers with a count: {i: (count, list, own children, held children, bag children)}"""
    P='Inventory._upgradeViewReceivers[%d].'
    F=['_upgradeCount','_currentUpgrades.Count','Transform.childCount','_mirrorHeld.childCount','_mirrorInventory.childCount']
    c=[val(b) for b in many(['get %s '%ME+P%i+f for i in range(35) for f in F])]
    out={}
    for i in range(35):
        r=c[i*5:i*5+5]
        if any(str(x) not in('0','None') and not str(x).startswith('!') for x in r): out[i]=r
    return out
def shot(name,w=1280):
    from PIL import Image
    p=e2e.BRIDGE/(name+'.png'); 
    if p.exists(): p.unlink()
    rr('shot '+name,errors_ok=True)
    for _ in range(40):
        if p.exists() and p.stat().st_size: break
        time.sleep(.25)
    time.sleep(.4)
    im=Image.open(p).convert('RGB'); im.thumbnail((w,w)); d=r'C:\Users\user\AppData\Local\Temp\claude\s\013884840735\scratchpad\shots'; __import__('os').makedirs(d,exist_ok=True); im.save(d+'/'+name+'.jpg',quality=85); p.unlink()
import shutil,importlib.util
def _load(p,n):
    sp=importlib.util.spec_from_file_location(n,str(p)); m=importlib.util.module_from_spec(sp); sys.modules['e2e']=e2e; sp.loader.exec_module(m); return m
f=_load(e2e.JOURNEYS/'08_first_move.py','fm')
def ctx():
    t=e2e.Context(g,e2e.Log(),None); return t
def mkspot(sid,start='manual',load=False,at=None,above=0):
    """capture the game as it stands -> a spot with that start state"""
    src=e2e.CONFIG/'savestates'/(sid+'-src.fosave')
    if src.exists(): src.unlink()
    b=rr('capture %s-src'%sid,timeout=240)[0]; print('capture',sid,b.lines[-1:],b.error or '')
    to=e2e.CONFIG/'savestates'/'segments'/(sid+'.fosave'); to.parent.mkdir(parents=True,exist_ok=True); shutil.copyfile(src,to)
    p=at or g.pos()
    e2e.segments(ctx(),f.spot(sid,p[0],p[1]+above,p[2],start=start,more='restore  = load' if load else ''))
class Log2:
    def __init__(s): time.sleep(2.6); s.l=e2e.Log(); s.m=s.l.mark()
    def since(s,pat=None):
        time.sleep(2.6); t=s.l.since(s.m); return [x for x in t.splitlines() if not pat or re.search(pat,x)]
def both():
    return {'num':nums(80),'cnt':counters(),'pcs':pieces()}
def ints(b): return [re.sub(r'^\[\d+\]\s*','',l.strip()) for l in b.lines[1:]] if not b.error else ['!'+str(b.error)[:50]]
def snap(axes=(80,138)):
    s={}
    L=['Inventory._quickSelectItemIds','Stats.CurrentArmorTypes','Stats.CurrentArmorHP','Clothing._wornClothingItems','Clothing._availableClothingOutfits','PassengerManifest._foundPassengersIds','Inventory.ItemsUpgradeCounters','Inventory.ItemsUpgradeCounters[80]','Inventory.ItemsUpgradeCounters[138]']
    V=['Inventory.Logs._logs','Stats.Armor','Stats.ArmorVis','Stats.ColdArmor','Stats.Stealth','Stats.BatteryCharge','Stats.PhysicalStrength.CurrentStrength','Stats.PhysicalStrength.CurrentWeight','Stats.Sanity.CurrentSanity','Stats.Health','Stats.Energy','Stats.Stamina','Stats.Fullness','Stats.Thirst','Stats.AirBreathing.RebreatherIsEquipped','Stats.WarmsuitModel.activeSelf','ReceipeBook._knownReceipes.Count','PassengerManifest._foundPassengersIdsCount','Transform.position','Inventory._possessedItems.Count','Inventory._upgradeCountersCount','Clothing._availableClothingOutfitCount','CurrentView']
    W=['get static:Clock Day','get static:TheForestAtmosphere Instance.TimeOfDay','type TreeHealth 60 max=20']
    sl=['get %s Inventory._equipmentSlots[%d]._itemId'%(ME,i) for i in range(5)]
    b=many(['get %s %s'%(ME,x) for x in L+V]+W+sl)
    for k,x in zip(L,b): s[k]=ints(x)
    for k,x in zip(V,b[len(L):]): s[k]=val(x)
    b=b[len(L)+len(V):]
    s['Day'],s['Time']=val(b[0]),val(b[1]); s['trees']=re.findall(r'(\d+) object\(s\)',' '.join(b[2].lines))
    s['worn']=['none' if x.error and 'null' in str(x.error) else val(x) for x in b[3:]]
    n=int(s['Inventory._possessedItems.Count'])
    c=[val(x) for x in many(['get %s Inventory._possessedItems[%d].%s'%(ME,i,q) for i in range(n) for q in('_itemId','_amount','_maxAmountBonus')])]
    s['items']={c[i*3]:(c[i*3+1],c[i*3+2]) for i in range(n) if (c[i*3+1],c[i*3+2])!=('0','0')}
    for a in axes: s['axe%d'%a]=nums(a)
    s['pieces']=pieces()
    return s
def diff(a,b,tol=0.0):
    out=[]
    for k in a:
        x,y=a[k],b.get(k)
        if x==y: continue
        if isinstance(x,dict): out+=['%s[%s]: %s -> %s'%(k,i,x.get(i),y.get(i)) for i in sorted(set(x)|set(y),key=str) if x.get(i)!=y.get(i)]
        else: out.append('%s: %s -> %s'%(k,x,y))
    return out
def craft(axe,item,n):
    C='call %s '%ME
    r0=[C+'Inventory.AddItem %d 1 true false null'%axe,C+'Inventory.AddItem %d %d true false null'%(item,n),C+'Inventory.AddItem 104 %d true false null'%n,'wait 0.5','press Inventory','wait 1.5',
     C+'Inventory.RemoveItem %d 1 false false'%axe,C+'Inventory.RemoveItem %d %d false false'%(item,n),C+'Inventory.RemoveItem 104 %d false false'%n,
     C+COG+'.Add %d 1 null'%axe,C+COG+'.Add %d %d null'%(item,n),C+COG+'.Add 104 %d null'%n,'wait 0.3','get %s %s._validRecipe._name'%(ME,COG),C+COG+'.DoCraft','wait 5','get %s %s._upgradeCog.enabled'%(ME,COG),'press Inventory','wait 1.5','get %s Inventory.CurrentView'%ME]
    b=rr(*r0,errors_ok=True); print('craft',[x.lines[-1:] or x.error for x in (b[13],b[16],b[19])])
def sh(s): print(json.dumps({k:v for k,v in s.items() if k!='items'})[:3500]); print('items',len(s['items']),{k:v for k,v in s['items'].items() if v[1]!='0' or k in('80','138','53','42','104')})
def cnts(item):
    b=rr('call %s Inventory.ItemsUpgradeCounters.get_Item %d'%(ME,item),errors_ok=True)[0]
    return ints(b) if not b.error else 'none'
_snap0=snap
def snap(axes=(80,138)):
    s=_snap0(axes)
    for a in axes: s['up%d'%a]=cnts(a); s.pop('Inventory.ItemsUpgradeCounters[%d]'%a,None)
    s.pop('ReceipeBook._knownReceipes.Count')
    return s
RUN=g.mod('practicerun') if 0 else 'OverlayPlugin._host._modules[practicerun]'
def pr_(f): return val(rr('get %s %s.%s'%(e2e.PLUGIN,RUN,f),errors_ok=True)[0])
def finish_run(sid):
    rf=e2e.CONFIG/'runs'/sid; n=len(list(rf.glob('*'))) if rf.exists() else 0
    rr('release all','tab close','select '+sid,'restart '+sid,timeout=200,errors_ok=True)
    e=time.time()+20
    while not f.holding(g) and time.time()<e: time.sleep(.2)
    print('holding',f.holding(g))
    rr('wait 0.5','axis Vertical 1 0.6','wait 0.8','release all','wait 9')
    rr('tp %.2f %.2f %.2f 270'%(f.END,f.Y,f.Z),'wait 0.2')
    e=time.time()+12
    while time.time()<e and not(rf.exists() and len(list(rf.glob('*')))>n): time.sleep(.3)
    print('run files',[p.name for p in rf.glob('*')] if rf.exists() else None)
    rr('call %s %s.CloseResults'%(e2e.PLUGIN,g.mod('runresults')),'tab close',errors_ok=True)
def quick(slot,item):
    h='INVENTORY/BackPackVisuals/Renderers/BackPack'
    b=rr('type TheForest.UI.QuickSelectCombine all',errors_ok=True)[0]
    m=[re.match(r'\s*(#-?\d+)\s+(\S+.*?)  \(',l) for l in b.lines]; m=[x for x in m if x and x.group(2).strip().endswith('BackPackVisuals/Renderers/BackPack')]
    if not m: print('no quick mat',b.lines); return
    h=m[0].group(1)
    x=rr('set %s QuickSelectCombine._combiningItemId %d'%(h,item),'call %s QuickSelectCombine.SetItemAsQuickSlot %d'%(h,slot),'get %s Inventory._quickSelectItemIds'%ME,errors_ok=True); print('quick',x[0].error,x[1].error,x[2].lines[1:])
def go_flat():
    if f.holding(g): rr('axis Vertical 1 0.2','wait 0.5',errors_ok=True)
    rr('release all','tp 650 95.15 -693 270','wait 1.2',errors_ok=True)
def logs(n):
    C='call %s Inventory.Logs.'%ME
    h=int(g.get(ME,'Inventory.Logs._logs'))
    while h>n: rr(C+'PutDown false true true null','wait 0.8',errors_ok=True); h-=1
    while h<n: rr(C+'Lift','wait 0.8',errors_ok=True); h+=1
def eq(i): return rr('call %s Inventory.Equip %d false'%(ME,i),'wait 1.5',errors_ok=True)[0].lines[-1:]
CL=g.mod if 0 else (lambda m:'OverlayPlugin._host._modules[%s]'%m)
def ask(text):
    l=CL('commandline')
    rr('call %s %s.TogglePanel'%(e2e.PLUGIN,l),'wait 0.4','call %s %s._s.Type "%s"'%(e2e.PLUGIN,l,text),'wait 0.4',errors_ok=True)
def spikes(): return rr('call static:ForestOverlay.Game.FrameTimer Spikes',errors_ok=True)[0].lines
def watch(sid):
    """WATCH; seconds from Enter to the replay on, by the game's clock (one line a frame)"""
    ask('watch '+sid); spikes()
    T='get static:UnityEngine.Time realtimeSinceStartup'; O='get %s %s._camOn'%(e2e.PLUGIN,RUN)
    b=rr(T,'call %s %s.Enter false'%(e2e.PLUGIN,CL('commandline')),errors_ok=True); t0=float(val(b[0])); on=None; e=time.time()+40
    while on is None and time.time()<e:
        b=rr(*[T,O]*40,errors_ok=True)
        for i in range(0,80,2):
            if val(b[i+1])=='True': on=float(val(b[i])); break
    sp=spikes(); print('WATCH',sid,'took',None if on is None else round(on-t0,2),'s; frames:',' '.join(sp)[:300]); return on is not None
def leave():
    spikes(); rr('call %s %s.ToggleReplayCamera'%(e2e.PLUGIN,RUN),'wait 4',errors_ok=True); print('left, on =',pr_('_camOn'),'; frames:',' '.join(spikes())[:300])
import hashlib,subprocess,os
SLOT=r'C:\Users\user\AppData\LocalLow\SKS\TheForest\0\SinglePlayer\Slot5'
def sha():
    return {n:hashlib.sha1(open(SLOT+'\\'+n,'rb').read()).hexdigest()[:10]+' %.0f'%os.path.getmtime(SLOT+'\\'+n) for n in sorted(os.listdir(SLOT)) if os.path.isfile(SLOT+'\\'+n)}
REPO=str(e2e.ROOT)
def real(*a,bg=False):
    c=[sys.executable,REPO+r'\scripts\sendinput.py']+[str(x) for x in a]
    if bg: return subprocess.Popen(c,cwd=REPO)
    r=subprocess.run(c,cwd=REPO,capture_output=True,text=True); print('input',a,(r.stdout+r.stderr).strip()[-120:])
def own_lines(L,pat=r'own game|SaveHold|xception|not restored|LoadStep|START STATE'):
    for x in L.since(pat):
        if 'Bridge #' not in x: print('  LOG',x[:330])
def notice():
    return val(rr('get %s OverlayPlugin._notice._title'%e2e.PLUGIN,errors_ok=True)[0])
SAVE='call %s Stats.JustSave'%ME
def sheet(out,*n,w=800):
    from PIL import Image
    ims=[Image.open('shots/%s.jpg'%x) for x in n]; ims=[i.resize((w,int(i.height*w/i.width))) for i in ims]
    c=2; H=ims[0].height; s=Image.new('RGB',(c*w,H*((len(ims)+1)//2)))
    for k,i in enumerate(ims): s.paste(i,((k%c)*w,(k//c)*H))
    s.save('shots/'+out+'.jpg',quality=85)
CMD='player/ControllerObjects/SpecialItems/CaveMapDrawer CaveMapDrawer.'
def pages():
    b=rr('type SelectPageNumber all max=600')[0]; m=[re.match(r'\s*(#-?\d+)\s+(\S.*?)  \(',l) for l in b.lines]; m=[x for x in m if x]
    v=[val(x) for x in many(['get %s Transform.parent.gameObject.activeSelf'%x[1] for x in m])]
    return sorted({x[2].rsplit('/',1)[0].replace('SurvivalBook/','') for x,y in zip(m,v) if y=='True'})
def world():
    s={'pages':pages()}
    b=many(['get %s_visitedAreas'%CMD,'get %s_worldVisitedAreas'%CMD,'find WallBuilt 9','type LOD_Trees 60 max=30','type TreeHealth 60 max=30','find Cut 45 max=20','type LogControler all','find Log 45 max=30'])
    def names(x): return sorted(re.sub(r'^\s*#-?\d+\s+','',l).split('  (')[0]+' '+(re.search(r'\((-?[\d.]+, -?[\d.]+, -?[\d.]+)\)',l) or [''])[0] for l in x.lines if '#' in l)
    s['cave map']=ints(b[0]).count('True'),len(ints(b[0])); s['world map']=ints(b[1]).count('True')
    for k,x in zip(('walls','lod trees','trees','cut'),b[2:6]): s[k]=names(x)
    s['log pickups']=len(names(b[7])); return s
def loghands(): return [val(x) for x in many(['get %s %s'%(ME,p) for p in ('Inventory.Logs._logs','Inventory.Logs._logsHeld[0].activeSelf','Inventory.Logs._logsHeld[1].activeSelf','Inventory._equipmentSlots[0]._itemId')]+['call %s Animator.GetBool logHeld'%ME])]
def round_trip(tag,sid,esc=False):
    a=snap((80,88)); w=world(); print(tag,'own:',{k:a[k] for k in('worn','Stats.CurrentArmorTypes','Stats.CurrentArmorHP','Inventory._quickSelectItemIds','Clothing._wornClothingItems','Stats.BatteryCharge')},'rocks',a['items'].get('53'),'hands',loghands()); shot(tag+'-0')
    print({k:(v if k in('pages','cave map','world map','walls') else len(v) if isinstance(v,list) else v) for k,v in w.items()})
    L=Log2(); on=watch(sid); rr('wait 0.5'); shot(tag+'-1')
    if esc: real('key',0.2,'01','0.06'); rr('wait 4')
    else: leave()
    b=snap((80,88)); w2=world(); shot(tag+'-2'); print('on',pr_('_camOn'),'hands',loghands()); print('DIFF','\n  '.join(['']+diff(a,b)+['world '+x for x in diff(w,w2)])); own_lines(L,r'own game is|xception|problems [1-9]|hands put back|held at capture'); sheet(tag,tag+'-0',tag+'-1',tag+'-2',w=640)
_d0=diff
def diff(a,b,tol=0):
    out=[]
    for k in a:
        x,y=a[k],b.get(k)
        if isinstance(x,list) and len(x)>10 and x!=y: out.append('%s: gone %s, new %s'%(k,[i for i in x if i not in y][:6],[i for i in y if i not in x][:6]))
    big=[k for k in a if isinstance(a[k],list) and len(a[k])>10]
    return _d0({k:v for k,v in a.items() if k not in big},b)+out
