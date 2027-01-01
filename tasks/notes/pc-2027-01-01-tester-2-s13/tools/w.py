t0=time.time(); mk=r.mark(); size=[g.get("static:UnityEngine.Screen",q) for q in ("width","height","fullScreen")]; winst("before")
i=o4.mode_row(r); was0=int(re.search(r"returned (\d+)","\n".join(g.run("call %s Index %d"%(o4.O,i))[0].lines)).group(1)); show("mode before",was0,o4.value(r,i))
def row(): v=o4.value(r,o4.mode_row(r)); o4.shut(r); g.run("wait 0.4"); return v
def front():
    if u.GetForegroundWindow()!=hw: SI.bring_to_front(); time.sleep(0.5)
def ae(tag,pic_=None):
    front(); combo(0x12,0x0D); time.sleep(3); winst(tag)
    if pic_: grab(pic_)
def choose(k): o4.pick(r,o4.mode_row(r),k); show("picked",o4.value(r,o4.mode_row(r))); o4.shut(r); time.sleep(1); front()
def wlog(): show([l[22:200] for l in r.said(mk).splitlines() if re.search("orderless|isplay mode|window style",l)][-16:],errs(mk))
def done():
    o4.pick(r,o4.mode_row(r),was0); o4.shut(r); g.run("call static:UnityEngine.Screen SetResolution %s %s %s"%(size[0],size[1],size[2].lower()),"wait 2"); winst("put back"); show("mode",row()); wlog(); show(round(time.time()-t0))
