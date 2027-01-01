# which object the pot in the replay is; does each WATCH / RESTART leave one more pot in the world
def pk(): return [re.sub(r"\s+"," ",l)[:120] for l in g.run("type PickUp 40 all max=60",errors_ok=True)[0].lines if "Pot" in l]
BB.clean(r); g.run("wait 1"); show("clean",pk()); BB.must(r,"Fire",*FA); BB.light(r,*FA); put_pot(); g.run(R33.home(r),"wait 1"); show("pot on",pk(),len(pots()))
S.show(r,R33.WATCHED); g.run("wait 1"); show("in the replay",pk(),"find",[l.strip()[:120] for l in g.run("find Pot",errors_ok=True)[0].lines][:8]); x.leave(r); g.run("wait 2"); show("after ESC",pk(),len(pots()))
R33.again(r,"e2e-r33-food-cooked"); g.run("wait 1"); show("RESTART of a spot with no pot",pk(),len(pots()),"bag",S.many(r,142))
