from sl import *
W=sys.argv[1]
if W=='pause' and not e2e.in_game(g): e2e.load_slot(ctx(),5); rr('set static:Cheats GodMode true')
R.window(1920,1080); R._undo=[]
ST=int(val(rr('get %s SliderTarget'%O)[0]))
def setv(k,v): rr('call %s SetSlider %d %.4f test'%(O,keys().index(k),v),'wait 0.2',errors_ok=True)
def q(k):
    b=many(['call %s SliderValue %d'%(O,keys().index(k)),'call %s KeyTarget'%O,'get static:UICamera selectedObject','get static:UICamera hoveredObject','get static:UICamera currentScheme']); t=int(rv(b[1])); f=lambda x:re.sub(r"#-?\d+ ",'',str(x)); return (float(rv(b[0]).split()[0]),keys()[t-ST] if t>=ST else t,f(val(b[2])),f(val(b[3])),val(b[4]))
s0=json.load(open('sl/start.json'))
for p,k,i in (('gameplay','VolumeMusic',None),('display','Contrast',3),('controls','Mouse X Sensitivity',0)):
    page(p); B=bars(p); b=B[i] if i is not None else [t for t in B if abs(t['y']-618)<9][0]; print(p,k)
    setv(k,.3); at(b['x0']+(b['x1']-b['x0'])*.5,b['y']); print('  hover',q(k)); dn(); up(); print('  click',q(k))
    for n,s in(('Right',RT),('Right',RT),('Left',LF),('Down',DN),('Right',RT),('Up',UP),('Up',UP),('Down',DN),('Left',LF)): key(s); print('  ',n,q(k),flush=True)
    if p=='display': shot('k1-%s'%W)
    setv(k,s0['s:'+k])
