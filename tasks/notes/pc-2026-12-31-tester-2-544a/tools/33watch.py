def bi(): return [vals("get %s BurnableItem._state"%l.split()[0],"get %s BurnableItem._fuel"%l.split()[0]) for l in g.run("type BurnableItem 6 all max=4")[0].lines if l.strip().startswith("#")]
def light():
    g.run(*s.STASH); g.run(s.add(81),s.equip(81),"wait 2"); cave()
    for _ in range(4):
        g.run("hold Lighter 1.2","wait 3")
        if "Burning" in str(bi()): break
def sh(n): r.shot(n); show(n,bi(),burns(),lum(n))
which='watch'
light(); t0=time.time(); sh("33-%s-0"%which)
if which=="watch": wc(); look("33-watch"); end(); sh("33-watch-esc")
for k in range(1,5): 
    time.sleep(max(0,t0+9*k-time.time()+4)); sh("33-%s-%d"%(which,k))
