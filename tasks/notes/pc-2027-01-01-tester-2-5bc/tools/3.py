r.step="5a-1"; h=BB.of(r,"ItemHolder",*B_,9)[0][0]; p=(654.14,-711.43)
g.run("set %s ItemHolder.Items 3"%h,*["call %s ItemHolder.ItemsRender[%d].SetActive true"%(h,i) for i in range(3)],errors_ok=True)
for d in (4,3,2.5,2,1.5):
    g.run(BB.ALL.probe("Stand",p[0],p[1]-d,0),*S.tilt(20),"wait 1.2"); show(d,[i for i in range(12) if BB.shows(r,["HolderWidgets[%d]"%i])], g.run("get %s ItemHolder.enabled"%h,"get %s ItemHolder.Items"%h,errors_ok=True)[0].lines)
show(r.folder/(r.shot("holder2")+".png"))
