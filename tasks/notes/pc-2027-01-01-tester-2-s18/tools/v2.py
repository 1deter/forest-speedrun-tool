mk=r.mark(); LK=e2e.PLUGIN+" "+g.mod("livelink")+"."; lv=lambda f: S.value(g.run("get %s%s"%(LK,f))[0]); on=lambda: G("debugview","_brightOn")
r.undo("call "+LK+"Stop \"test\""); show(L.do(r,"rebind fullbright n")); g.run("wait 6"); f0=on()
g.run("call %sReplyKey"%LK,"wait 0.5"); show("typing",lv("_typing")); K("31",0.3); K("14",0.3); K("31",0.3); pic("v2-typed"); show("text",lv("_replyText"),"bright",f0,on(),"typing",lv("_typing"))
K("01",0.5); show("after ESC",lv("_replyMode"),"menu",x.paused_menu(r),"text",lv("_replyText")); K("31",0.5); show("N in play",on()); pic("v2-n"); K("31",0.5); show("back",on())
# a list open in the window: F7, then F2
p.show(r,six.ONE); clk("v2-edit","EDIT",last=False); i=find("v2-c","AVERAGE"); r.real("click",0.1,int(i[0]+10),int(i[1]+i[3]/2)); g.run("wait 0.5"); b0=on(); K("31",0.3); show("list",anyopen(),"bright",b0,on(),"query",G("practicerun","_cmpDd._pick.Query")); pic("v2-list")
mk2=r.mark(); K("41",0.8); show("F7: list",anyopen(),"page",r.g.get("static:ForestOverlay.Core.Dropdown","AnyOpen")); pic("v2-f7"); show([l[:160] for l in r.said(mk2).splitlines() if "Bridge" not in l and l.strip()][:5]); K("3c",0.8); pic("v2-f2"); show("list",anyopen())
L.do(r,"rebind fullbright default"); show(errs(mk))
