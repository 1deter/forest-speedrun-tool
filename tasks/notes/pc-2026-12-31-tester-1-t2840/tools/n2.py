def near_(at): g.run("tp %.2f %.2f %.2f 270"%(at[0]+1.6,at[1]+1.6,at[2]),"wait 0.4",*s.tilt(45)); g.run("wait 0.6")
def alldrops(): return {k:v for k,v in roots().items() if re.search(DROP,v)}
def ends(tag,sid,at,eye=None,leave=lambda:x.leave(r)):
    """before, in the replay (free camera over the place; the runner's eyes at `eye` s), after"""
    near_(at); d0={k:pos(k) for k in alldrops()}; pic(tag+"-before"); m=r.mark(); s.show(r,sid)
    if eye is not None: s.view(r,"FirstPerson"); g.run(*s.stand(r,eye)); pic(tag+"-eyes")
    s.view(r,"Free"); over_(at,1.6,1.6,45); pic(tag+"-free"); over_(at,5,5,45); pic(tag+"-free2"); show("in the replay",{k:pos(k) for k in d0})
    leave(); near_(at); pic(tag+"-after"); show("LOG",*["\n  "+l for l in seen(m)]); show("PLACES",*["\n  %s %s -> %s"%(k,v,pos(k)) for k,v in d0.items()])
import subprocess,sys
def key(c): subprocess.run([sys.executable,"scripts/sendinput.py","key","0.15",c,"0.06"],capture_output=True,text=True)
def esc(): 
    key("01"); time.sleep(1.5); show("replay on after the ESC key",x.on(r)); x.leave(r)
c=C1[-1]; ends("s1",W,pos(c),leave=esc)
n0=pos(c); g.run("set %s Transform.position 645.5,93.3,-693.0"%c,"wait 1.5"); show("club moved to",pos(c)); g.run("tp %.2f %.2f %.2f 270"%tuple(P1),"wait 0.4",*s.tilt(20)); g.run("wait 0.5"); pic("s1b-live")
ends("s1b",W,pos(c),eye=2.0)
