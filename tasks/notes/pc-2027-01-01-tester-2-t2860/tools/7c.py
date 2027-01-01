# a pot really thrown down, as the control of the list; FakeDrop is the game's own
E_=r.shared("side_by_side"); g.run(E_.add(142,1),*BB.look_at(*FA,back=2)); b("call %s Inventory.FakeDrop 142"%LP,"call %s Inventory.FakeDrop 142 null"%LP); g.run("wait 1.5"); show("lying",lying(5)); g.run(*S.tilt(45)); pic("s7-drop")
ls=g.run("type PickUp 60 all max=80",errors_ok=True)[0].lines; show(len(ls),[re.sub(r"\s+"," ",l)[:110] for l in ls][:5]); b("find Pot_1_PickUP_Dynamic")
