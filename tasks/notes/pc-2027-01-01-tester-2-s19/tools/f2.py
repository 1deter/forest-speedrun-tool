u_="%s %s.Ctx.Notice"%(e2e.PLUGIN,g.mod("update"))
show([b_.error or b_.lines for b_ in g.run('call %s.ShowAt NotDone "RUN PAGE NOT OPENED" "sending runs is off" settings Settings %s'%(u_,"PAGE ROW"),errors_ok=True)])
for W_,H_ in ((3840,2160),):
    b_=g.run("call static:UnityEngine.Screen SetResolution %d %d false"%(W_,H_),"wait 3",errors_ok=True); got=[g.get("static:UnityEngine.Screen",q) for q in ("width","height")]; show("asked",W_,H_,"got",got,"call",b_[0].error); pic("f2-4k-title")
    from PIL import Image
    show("picture",Image.open(r.folder/"f2-4k-title.png").size)
