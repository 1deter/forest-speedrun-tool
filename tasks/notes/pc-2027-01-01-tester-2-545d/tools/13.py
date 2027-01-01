S_=r.shared("side_by_side")
for p_ in ((636,97,-720),(636,45,-430),(560,84,-600),(500,90,500)):
    g.run(r.shared("buildings").probe("Stand",p_[0],p_[2],0),"wait 4"); n=[l for l in g.run("type PickUp 120 max=400",errors_ok=True)[0].lines]; st=[l for l in n if "stick" in l.lower()]; show(p_,len(n),[l[:130] for l in st][:3])
    if st: break
pic("13-a")
