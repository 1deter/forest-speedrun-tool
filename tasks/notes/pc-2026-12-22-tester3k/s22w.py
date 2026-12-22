"""s22w.py: a run with feathers and teeth on the axe (one feather more at 4.x s), watched with a bare axe and with an axe that has glass; then a bare run and an older run with that axe"""
import recx,wp
P="call static:RD534Pv "; I="call static:TheForest.Utils.LocalPlayer Inventory."; S="s-51a000000003"
L=[I+"Equip 80 false","axis Vertical 1 0.15","wait 1.5",P+"Bare",P+"Stick 42 3 0.2",P+"Stick 60 2 0.45","wait 1.5",P+"Held false","shot x22a",P+"Stick 42 1 0.6","wait 1.5",P+"Held false","shot x22b","tp 650 96 -664 0","wait 1"]
def pr(r):
    for c,t in r:
        if ("Pv" in c and "Stick" not in c) or "rror" in t: print(c[-24:],"=>",t[t.find("returned")+9:][:600])
pr(recx.rec("u2",L,pre=[I+"AddItem 80 1 true false null"],timeout=40))
Q=[]
def w(run,tag,own,ts):
    global Q
    Q+=["restart "+S,"waitidle 20","wait 0.5",I+"Equip 80 false","wait 1.3",P+"Bare"]+([P+"Stick 37 3 0.2",P+"Stick 42 5 0.3"] if own else [])+[P+"Held false","R.Watch C:/ForestCopies/x3/runs/%s.run %s"%(run,S),"wait 2.3"]
    for i,(t,v) in enumerate(ts): Q+=["R.At %s %s 100"%(t,v),"wait 0.4",P+"Held true","shot y%s%d"%(tag,i)]
    Q+=["R.Stop","wait 0.4",P+"Held false"]
T=(("3.2","FirstPerson"),("5.2","FirstPerson"),("5.2","ThirdPerson"))
w("u2","b",False,T); w("u2","o",True,T); w("u0","n",True,(("3","FirstPerson"),)); w("fire1","old",True,(("3","FirstPerson"),))
pr(wp.go("\n".join(Q),60,True))
