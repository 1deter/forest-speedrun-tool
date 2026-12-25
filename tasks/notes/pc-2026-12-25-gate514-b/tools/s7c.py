from lab import *
from s7b import W
def cann():
    b=rr('get %s MutantControler.activeCannibals'%W)[0]; hs=re.findall(r'(#-?\d+) ',' '.join(b.lines)); p=g.pos(); out=[]
    for h,x in zip(hs,many(['get %s Transform.position'%h for h in hs])):
        try: q=e2e.parse_vec(' '.join(x.lines)); out.append((round(sum((a-b)**2 for a,b in zip(p,q))**.5,1),h))
        except Exception: pass
    return sorted(out)
def full():
    ks=['Stats.Health','Stats.HealthTarget','Stats.Armor','Stats.BloodInfection.Infected','Stats.FoodPoisoning.Infected','Stats.IsBloody','Stats.Dead']
    s={k:val(x) for k,x in zip(ks,many(['get %s %s'%(ME,k) for k in ks]))}
    s['hp']=ints(rr('get %s Stats.CurrentArmorHP'%ME)[0]); s['types']=ints(rr('get %s Stats.CurrentArmorTypes'%ME)[0]); s['hold']=f.holding(g); return s
if __name__=='__main__':
    rr('tp 535 58 22 180','wait 1.5',errors_ok=True); p=g.pos(); c=cann(); print(p,c[:5])
    hs=[h for d,h in c][:3]
    rr(*['set %s Transform.position %.2f,%.2f,%.2f'%(h,p[0]+dx,p[1]+.3,p[2]+dz) for h,(dx,dz) in zip(hs,((0,-4),(3.5,-2),(-3.5,-2.5)))],errors_ok=True)
    src=e2e.CONFIG/'savestates'/'e2e-g-camp-src.fosave'
    b=rr('capture e2e-g-camp-src',timeout=100)[0]; print(b.lines[-1:],b.error)
    shutil.copyfile(src,e2e.CONFIG/'savestates'/'segments'/'e2e-g-camp.fosave')
    if 'e2e-g-camp' not in (e2e.CONFIG/'segments'/'e2e.txt').read_text(): e2e.segments(ctx(),f.spot('e2e-g-camp',p[0],p[1],p[2],yaw=180,start='event first-input'))
    rr('set static:Cheats GodMode false','restart e2e-g-camp','wait 3',errors_ok=True); print('restart',full(),cann()[:5]); shot('camp1'); rr('wait 3'); print(cann()[:4],full())
