def drawn(tag):
    to=r.folder/("dr-%s.txt"%tag); g.run(BB.probe("Drawn",*FA,1.2,to),errors_ok=True)
    from collections import Counter
    return Counter(l.split("|")[3][:44] for l in open(str(to),encoding="utf-8") if len(l.split("|"))>8)
def view_(bk=3,pt=58): g.run(*BB.look_at(*FA,back=bk),*S.tilt(pt),"wait 1")
def pots(): return BB.of(r,"CookStew",*FA)
def potinfo():
    o=[]
    for h,a in pots():
        c=re.search(r"#-?\d+"," ".join(g.run("get %s CookStew._cookController"%h)[0].lines).split("=",1)[-1]).group(0)
        v=[S.value(q) if not q.error else "ERR" for q in g.run("get %s Cook._startTime"%c,R33.NOW,"get %s Cook.CurrentStatus"%c,"get %s Transform.childCount"%c,"get %s Cook._doneTime"%c,errors_ok=True)]
        o.append((h,c,"age",round(S.number(g.run(R33.NOW)[0])-float(v[0]),1),v[2],"doneTime",v[4],"children",v[3]))
    return o
def put_pot():
    E_=r.shared("side_by_side"); g.run(E_.add(142,1),E_.equip(142),"wait 2","set %s Inventory.RightHand.ActiveBonus CleanWater"%LP,errors_ok=True); view_(); g.run("press Craft 5","wait 1.5"); return len(pots())
def ingredient(rotate=False): g.run(*(["press Rotate 5","wait 0.6"] if rotate else []),"press Craft 5","wait 0.8")
