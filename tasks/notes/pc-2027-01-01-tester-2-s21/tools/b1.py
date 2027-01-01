w16=P.load_file(e2e.ROOT/"tests"/"rounds"/"16_practice_spot.py","r16h")
PM=e2e.PLUGIN+" "+g.mod("practice")+"."; n=int(S.value(g.run("get %s_library.All.Count"%PM)[0])); cs=[S.value(q).strip('"') for q in g.run(*["get %s_library.All[%d].Category"%(PM,i) for i in range(n)])]; nms=[S.value(q).strip('"') for q in g.run(*["get %s_library.All[%d].Name"%(PM,i) for i in range(n)])]
me=nms.index("e2e-r16-rows"); show(n,sorted(set(cs)),"rows",cs[me]); k=0; bk=[]
for i,(c,nn) in enumerate(zip(cs,nms)):
    if nn.startswith("e2e") and nn!="e2e-r16-rows" and k<14: g.run('set %s_library.All[%d].Category GROUPE%d'%(PM,i,k)); bk.append("set %s_library.All[%d].Category e2e"%(PM,i)); k+=1
z_=[i for i,c in enumerate(cs) if c=="zz"]; [g.run("set %s_library.All[%d].Category GROUPE%d"%(PM,i,8+j)) for j,i in enumerate(z_[:1])]; bk+=["set %s_library.All[%d].Category zz"%(PM,i) for i in z_]
g.run("set %s_groupsDirty true"%PM,"wait 0.3"); show("renamed",k,"now",[S.value(q) for q in g.run(*["get %s_library.All[%d].Category"%(PM,i) for i in range(n)])][:12])
p.show(r,w16.ROWS,p.EDIT); g.run("wait 0.5"); i=find("f2v","Group"); r.real("click",0.1,1080,int(i[1]+i[3]/2)); g.run("wait 0.6"); o=ds("group"); r.shot("f2"); GB=(590,150,1130,850); cr("f2c","f2",GB,500)
r.real("key",0.1,"12",0.06); g.run("wait 0.4"); o=ds("E typed"); r.shot("f3"); cr("f3c","f3",GB,500)
if o["open"]=="True" and int(o["Count"])>8:
    X,Y,W,H=box_(); bx=X+W-5; dragp("f4",bx,Y+10,bx,Y+H-5,1.2,GB); r.real("hover",0.1,int(bx),int(Y+H-15)); r.real("hover",0.1,int(bx)-1,int(Y+H-25)); g.run("wait 0.3"); ds("bar hovered"); K("1c",0.6); show("ENTER: group",p.field(r,"_selected.Category"),"open",anyopen()); pic("f5"); cr("f5c","f5",GB,500); sheet("group",["f2c","f3c","f4-rc","f5c"],4)
if o["open"]=="True" and anyopen()=="True": K("01",0.4)
me=[S.value(q).strip('"') for q in g.run(*["get %s_library.All[%d].Name"%(PM,i) for i in range(n)])].index("e2e-r16-rows"); g.run(*bk); g.run("set %s_library.All[%d].Category e2e"%(PM,me),"set %s_groupsDirty true"%PM)
