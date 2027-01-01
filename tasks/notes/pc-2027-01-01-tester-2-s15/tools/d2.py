QS="static:TheForestQualitySettings"; old=sb.value(g.run("get %s UserSettings.ShadowLevel"%QS)[0]); r.undo("set %s UserSettings.ShadowLevel %s"%(QS,old))
hb="call %s %%s"%V.path(r,"SetHidden","caveblockers"); r.undo(hb%"false"); cnt=lambda: g.get(V.BOXES,"Hidden")
print([b_.error for b_ in g.run(sb.add(51),sb.equip(51),"wait 2.5",errors_ok=True)])
for lv in ("VeryHigh",old):
    g.run("set %s UserSettings.ShadowLevel %s"%(QS,lv),"wait 1.5")
    for tag,pose in (("door",lp.here(r)),):
        for yaw in (89,269):
            g.run("tp %.2f %.2f %.2f %d"%(pose+(yaw,)),"wait 1.5"); n_="d2-%s-%d"%(lv,yaw)
            r.shot(n_+"-a"); r.shot(n_+"-b"); g.run(hb%"true","wait 1.5"); c_=cnt(); r.shot(n_+"-c"); g.run(hb%"false","wait 1"); r.shot(n_+"-d")
            show(lv,yaw,"boxes hidden",c_,"lum",[lum(n_+"-"+q)[1] for q in "abcd"],"noise",V.changed(r,n_+"-a",n_+"-b"),"hidden vs shown",V.changed(r,n_+"-b",n_+"-c"),"back",V.changed(r,n_+"-c",n_+"-d"))
show("level now",g.run("get %s UserSettings.ShadowLevel"%QS)[0].lines); crop("d2",["d2-VeryHigh-89-b","d2-VeryHigh-89-c","d2-VeryHigh-269-b","d2-VeryHigh-269-c"],None,2,1100); end()
