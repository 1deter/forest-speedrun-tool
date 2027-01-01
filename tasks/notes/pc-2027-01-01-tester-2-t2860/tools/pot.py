# T-2860: the pots lying near the fire, the pot's own clock, and waits by the game's time
import gzip
def now_(): return S.number(g.run(R33.NOW)[0])
def lying(near=3):
    """every pot pickup within `near` m of the fire, active or not: name, place, switched off or not"""
    o=[]
    for l in g.run("type PickUp 60 all max=80",errors_ok=True)[0].lines:
        a=S.PLACE.search(l)
        if "Pot" in l and a and ((float(a.group(1))-FA[0])**2+(float(a.group(3))-FA[1])**2)**.5<near: o.append(re.sub(r"\s+"," ",l.strip())[:110])
    return o
def clock_():
    """[now, start, done, age, status] of each pot on the fire"""
    o=[]
    for h,a in pots():
        c=re.search(r"#-?\d+"," ".join(g.run("get %s CookStew._cookController"%h)[0].lines).split("=",1)[-1]).group(0)
        q=g.run(R33.NOW,"get %s Cook._startTime"%c,"get %s Cook._doneTime"%c,"get %s Cook.CurrentStatus"%c,"get %s Transform.childCount"%c,errors_ok=True); v=[S.value(w_) for w_ in q]
        o.append([round(float(z),1) for z in v[:3]]+["age",round(float(v[2])+float(v[0])-float(v[1]),1),v[3],"children",v[4]])
    return o
def said_(mk): return [l.split("] ",1)[-1][:200] for l in r.said(mk).splitlines() if "FoodKeeper" in l or "[Error" in l or ("[Warning" in l and "SteamAPI" not in l)]
def done_by(t0,limit=60):
    """waits until the pot's status is no longer Cooking: the seconds of the game's time since t0"""
    end=time.time()+limit
    while time.time()<end:
        c=clock_()
        if c and c[0][5]!="Cooking": return round(c[0][0]-t0,1),c
        g.run("wait 0.5")
    return None,clock_()
def litfire():
    if not BB.of(r,"Fire2",*FA): BB.must(r,"Fire",*FA)      # the clean state holds the fire of piece 1 already
    if BB.lit(r,*FA)!="True": BB.light(r,*FA)
    g.run("wait 1"); show("fires",len(BB.of(r,"Fire2",*FA)),"lit",BB.lit(r,*FA))
def again_(sid): mk=r.mark(); g.run("restart "+sid,timeout=300); return mk
SPOT="e2e-t2860-fire"      # a start with the lit fire and no pot, and a run of it
def spot():
    def ready(r): litfire(); g.run(R33.home(r)); return []
    return S.film(r,SPOT,[(1.5,lambda r,out:g.run(*BB.look_at(*FA,back=3)),None),(0,BB.seen("fire",*FA,3),None),(0,("wait 14",),None),(0,BB.seen("late",*FA,3),None)],state={"hands":True,"prepare":ready})
def move_(): g.run("release all","axis Vertical -1 0.3","wait 0.6",errors_ok=True)   # out of the wait for the first move
def above(tag):
    """the replay's free camera over the fire, a picture"""
    FC=RC+"._replayCam"; S.view(r,"Free"); g.run("set %s._pos %.2f,%.2f,%.2f"%(FC,FA[0]-1.8,95.6,FA[1]),"set %s._yaw 90"%FC,"set %s._pitch 55"%FC,"wait 0.8"); pic(tag)
def clock_():
    """[now, start, done, age, status] of each pot on the fire, by its Cook: a done stew has no CookStew switched on any more"""
    o=[]
    for c,a in BB.of(r,"Cook",*FA):
        q=g.run(R33.NOW,"get %s Cook._startTime"%c,"get %s Cook._doneTime"%c,"get %s Cook.CurrentStatus"%c,"get %s Transform.childCount"%c,"get %s GameObject.name"%c,errors_ok=True); v=[S.value(w_) for w_ in q]
        o.append([round(float(z),1) for z in v[:3]]+["age",round(float(v[2])+float(v[0])-float(v[1]),1),v[3],"children",v[4],str(v[5])[:24]])
    return o
def fires_(): return [re.sub(r"\s+"," ",l.strip())[:120] for l in g.run("type Fire2 60 all max=20",errors_ok=True)[0].lines if "640.0" in l]
import shutil
CS=r.shared("05_clock_start")
def full_of(sid):
    """a second spot with the same start state, its RESTART a Full load"""
    f=CS.first(r); d=e2e.CONFIG/"savestates"/"segments"; shutil.copyfile(d/(sid+".fosave"),d/(sid+"-full.fosave"))
    e2e.segments(r.context(),f.spot(sid+"-full",f.X,x.calm(r),f.Z,start="manual",more="restore  = load")); return sid+"-full"
def food_line(sid):
    p=e2e.CONFIG/"savestates"/"segments"/(sid+".fosave"); d=open(str(p),"rb").read(); d=gzip.decompress(d) if d[:2]==b"\x1f\x8b" else d
    return [l[:160] for l in d.decode("utf-8","replace").splitlines() if re.match(r"\W*food",l)][:4]
def round_(tag,sid,full=False,wait=45):
    """RESTART of it: the pot's clock in the first moments, how long after the load it is done"""
    mk=again_(sid); c=clock_(); show(tag,"first",c); g.run("wait 1"); show(tag,"+1",clock_()); t0=c[0][1] if c else now_()
    if wait: show(tag,"done, s after the load",done_by(t0,wait))
    show(tag,"way",re.findall(r"in place: done in \d+ ms|[Ff]ull load[^\r\n]{0,60}",r.said(mk))[:2],"lying",lying(),said_(mk))
