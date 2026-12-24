from o_hit import *
"""the hits (health logged), then a death with the health at 4"""
R(probe("Stand",642,-683,0),"wait .5","set player PlayerStats.Health 100"); m=t.log.mark()
n=0; e=time.time()+45; hp=[]; mv=0
enemy(642,96.5,-680); R("wait .4"); dead=False
while time.time()<e and not dead:
    h,d=near()
    if h is None: enemy(642,96.5,-680); R("wait .4"); continue
    r=R(*mad(h,0,0,0),"get player PlayerStats.Health"); v=float(re.search(r"= ([-\d.]+)",str(r[-1].lines)).group(1))
    if not hp or abs(hp[-1][1]-v)>.5: hp.append((round(time.time()-e+45,2),v))
    s=t.log.since(m); k=len(re.findall(r"hit-by-enemy \(",s)); dead="Death (Capture" in s
    if k>n:
        n=k; print("hit",n,hp[-1],flush=True); R("shot h%d"%min(n,3))
        if n>=2: R("wait 1","set player PlayerStats.Health 4")
    if d>8 and time.time()-mv>3: mv=time.time(); bring(h,642,-680)
print("dead",dead,"hits",n,hp); sheet(["h1","h2","h3"][:n],3)
