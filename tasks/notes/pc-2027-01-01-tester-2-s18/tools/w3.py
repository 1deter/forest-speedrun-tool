import threading
mk=r.mark(); H=r.shared("50_hundred_book"); CO=e2e.PLUGIN+" "+g.mod("collectibles")+"."; LPI="call static:TheForest.Utils.LocalPlayer Inventory."
ln=lambda t:show(t,[[S.value(q) for q in g.run("get %s_timerLines[%d].Label"%(CO,i),"get %s_timerLines[%d].Found"%(CO,i),errors_ok=True)] for i in (0,1)])
clk("w3-miss","MISSING",last=False); g.run("tab close","wait 0.5"); ln("before")
g.run(LPI+"RemoveItem 88 1 true true","wait 2",errors_ok=True); ln("one axe out"); pic("w3-out"); g.run(S.add(88),"wait 1.2"); pic("w3-in"); g.run("wait 1.5"); ln("back in")
show(L.do(r,"rebind show what is missing "+H.HOLD)); t_=threading.Thread(target=lambda: r.real("key",0,H.SCAN,4)); t_.start(); g.run("wait 1.5"); show("peek",S.value(g.run("get %s_peeking"%CO)[0])); pic("w3-held"); t_.join(); g.run("wait 0.5"); pic("w3-gone"); L.do(r,"rebind show what is missing default")
show("calls",[l[:200] for l in r.said(mk).splitlines() if "RemoveItem" in l][:2],errs(mk))
