r.shot("32-ball-later"); show("ball later",lum("32-ball-later"),burns()); m=wc(); g.run("wait 1"); end(); g.run("wait 3"); r.shot("32-ball-again"); show("3 s after a second ESC",lum("32-ball-again"),errs(m))
g.run("aim" if 0 else "wait 0.1")
def held(n,item):
    g.run(*s.STASH); g.run(s.add(item),s.equip(item),"wait 2"); cave(); g.run("hold AltFire 1.2",errors_ok=True) if 0 else None; r.shot(n+"-own"); show(n,vals("get %s Inventory.RightHand._itemId"%ME),"mark drawn:",[l for l in marks() if "inactive" not in l]); wc(); look(n); show("diff",diff(n+"-player","19-empty-player"),diff(n+"-free","19-empty-free")); end(); r.shot(n+"-esc")
held("32-spear",56); held("32-molotov",71); show(errs(m))
