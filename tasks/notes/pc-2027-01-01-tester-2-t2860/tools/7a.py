# can the list see a pot lying there at all? the raw list, then a pot dropped
ls=g.run("type PickUp 60 all max=80",errors_ok=True)[0].lines; show(len(ls),[re.sub(r"\s+"," ",l)[:110] for l in ls[:4]],"Pot",[re.sub(r"\s+"," ",l)[:110] for l in ls if "Pot" in l][:5])
E_=r.shared("side_by_side"); move_(); g.run(E_.add(142,2),E_.equip(142),"wait 2"); g.run(*BB.look_at(*FA,back=2.2),*S.tilt(30)); pic("s7-hand"); b("get %s Inventory.RightHand._itemId"%LP); g.run("press Drop 5","wait 2"); b("get %s Inventory.RightHand._itemId"%LP); show("lying",lying(5)); pic("s7-drop")
ls=g.run("type PickUp 60 all max=80",errors_ok=True)[0].lines; show(len(ls),"Pot",[re.sub(r"\s+"," ",l)[:110] for l in ls if "Pot" in l][:5])
