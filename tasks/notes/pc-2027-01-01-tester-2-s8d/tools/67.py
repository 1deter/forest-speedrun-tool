# is the pot in the replay of the meat run his own? the same from a world with no pot, then with one
def look_(tag):
    o=S.known(r,R33.WATCHED); at=(640.0,92.84,-704.1); FC=RC+"._replayCam"; show(tag,"own before",[a for a in potinfo()],"Cooks",len(BB.of(r,"Cook",*FA))); mk=S.show(r,R33.WATCHED); S.view(r,"Free")
    g.run(*S.stand(r,o["at"]["cooked"]["t"]),"set %s._pos %.2f,%.2f,%.2f"%(FC,at[0]-1.6,at[1]+2.6,at[2]),"set %s._yaw 90"%FC,"set %s._pitch 58"%FC,"wait 1"); r.shot("leak-"+tag)
    show(tag,"in it: Cook",[l.strip()[:110] for l in g.run("type Cook 5000 all max=8")[0].lines][:6],"CookStew",[l.strip()[:110] for l in g.run("type CookStew 5000 all max=8")[0].lines][:5]); x.leave(r); g.run("wait 1.5"); show(tag,"after",potinfo(),"Cooks",len(BB.of(r,"Cook",*FA)),errs(mk)[:2])
BB.clean(r); g.run("wait 1"); look_("none"); BB.must(r,"Fire",*FA); BB.light(r,*FA); put_pot(); look_("pot")
