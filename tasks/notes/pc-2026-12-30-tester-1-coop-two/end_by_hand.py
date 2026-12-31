# The `end` check by hand: as scripts/coop_checks.py end(), but Esc is watched frame by frame and the pause menu it opens is closed again.
import sys,os
os.chdir(sys.argv[1]); sys.path.insert(0,"scripts")
import importlib.util
s=importlib.util.spec_from_file_location("cp","scripts/coop-pair.py"); m=importlib.util.module_from_spec(s); s.loader.exec_module(m)
import coop_checks as C
h=m.Side("host",r"C:\ForestCopies\2"); j=m.Side("join",r"C:\ForestCopies\3")
c=C.Checks(h,j,lambda t:print(t,flush=True))
ME,W=C.ME,C.WORLD
view=lambda s:s.get(ME,"Inventory.CurrentView")
label=lambda s:s.get(W,"HudGui.MpEndCrashLabel.text")
lab_on="get %s HudGui.MpEndCrashLabel.gameObject.activeInHierarchy"%W
gv="get %s Inventory.CurrentView"%ME
def rows(r): return [ (l[0].split(" = ")[-1] if l and not e else "ERR "+str(e)) for l,e in r]
def changes(v): return [t for i,t in enumerate(v) if i==0 or t!=v[i-1]]
for s in (h,j): c.outside(s)
b={h:c.lab(h,0),j:c.lab(j,1.5)}
def take(s):
    s.do("set %s activateEndCrash.enabled true"%b[s],"hold Take 1","wait 1.5"); s.do("hold Take 1","wait 1.5")
    if view(s)!="EndCrash": raise C.Stop("%s stands in view %s"%(s.name,view(s)))
marks={s:c.mark(s) for s in (h,j)}
take(h)
print("host took it: label",label(h),"view",view(h),"label shown",rows(h.run(lab_on)))
c.look(h,"hand-1","host has taken it")
r=h.run("press Esc",*([gv]*12))
print("Esc for 1 frame, his view in the 12 frames after:",rows(r[1:]))
print("label",label(h),"shown",rows(h.run(lab_on)),"button enabled",h.get(b[h],"activateEndCrash.enabled"))
c.look(h,"hand-2","after Esc")
if view(h)=="Pause":
    h.do("press Esc","wait 0.5"); print("a second Esc: view",view(h))
c.look(h,"hand-3","pause menu closed")
take(h)
print("host took it again: label",label(h),"; the second player's game: label",label(j),"view",view(j))
watch=["get %s HudGui.MpEndCrashLabel.text"%W,"wait 0.1"]*35
j.do("set %s activateEndCrash.enabled true"%b[j],"hold Take 1","wait 1.5")
p={h:h.post(*watch),j:j.post("hold Take 1",*watch)}
for s in (h,j):
    t=[l[0].split(" = ")[-1] for l,e in s.collect(p[s]) if l and not e and " = " in l[0]]
    c.read("both have taken it: what %s's label said, in turn"%s.name,"2/2 among it",changes(t) or None,lambda v:any("2/2" in x for x in v))
for s in (h,j): s.run("shot coop-hand-cut-%s"%s.name)
for s in (h,j):
    s.sleep(6)
    ev=c.lines(s,marks[s],r"Game event: ((?:end-|game-end)\S*)")
    c.read("%s: the end's events in its log"%s.name,"end-button-crash, end-button and game-end, each once",ev,lambda v:[v.count(x) for x in ("end-button-crash","end-button","game-end")]==[1,1,1])
    c.look(s,"end-2","the crash cutscene runs")
print("%d failed, %d not read"%(c.failed,c.unread))
