import ctypes, sys as _s
from ctypes import wintypes
_s.path.insert(0,str(e2e.ROOT/"scripts")); import sendinput as SI
u=SI.user32; hw=SI._game_window(); o4=r.shared("41_game_options")
def winst(tag):
    a=wintypes.RECT(); u.GetWindowRect(hw,ctypes.byref(a)); st=u.GetWindowLongW(hw,-16)&0xffffffff
    sc=[g.get("static:UnityEngine.Screen",q) for q in ("width","height","fullScreen")]
    show(tag,"rect",(a.left,a.top,a.right,a.bottom),"caption",bool(st&0xC00000==0xC00000),"min",bool(u.IsIconic(hw)),"front",u.GetForegroundWindow()==hw,"Screen",sc,"borderless",g.get(e2e.PLUGIN,g.mod("displaymode")+"._borderless.Value"))
def combo(a,b_):
    u.keybd_event(a,0,0,0); time.sleep(0.08); u.keybd_event(b_,0,0,0); time.sleep(0.08); u.keybd_event(b_,0,2,0); time.sleep(0.08); u.keybd_event(a,0,2,0)
def grab(n):
    if u.GetForegroundWindow()!=hw: show(n,"not in front, no picture"); return
    from PIL import ImageGrab
    r_=wintypes.RECT(); u.GetWindowRect(hw,ctypes.byref(r_)); im=ImageGrab.grab((r_.left,r_.top,r_.right,r_.bottom),all_screens=True); im.resize((im.width//3,im.height//3)).convert("RGB").save(r.folder/(n+".png")); show(r.folder/(n+".png"))
t0=time.time(); mk=r.mark(); size=[g.get("static:UnityEngine.Screen",q) for q in ("width","height","fullScreen")]; winst("before")
i=o4.mode_row(r); was0=int(re.search(r"returned (\d+)","\n".join(g.run("call %s Index %d"%(o4.O,i))[0].lines)).group(1)); show("mode before",was0,o4.value(r,i))
try:
    o4.pick(r,i,2); g.run("wait 1"); SI.bring_to_front(); winst("BORDERLESS"); show("row",o4.value(r,o4.mode_row(r))); o4.shut(r); g.run("wait 0.5"); grab("w0")
    combo(0x12,0x09); time.sleep(1.5); winst("Alt+Tab away"); combo(0x12,0x09); time.sleep(1.5); winst("Alt+Tab back"); 
    if u.GetForegroundWindow()!=hw: SI.bring_to_front(); time.sleep(0.5); winst("brought back")
    grab("w1")
    u.ShowWindow(hw,6); time.sleep(1.5); winst("minimised"); time.sleep(1.5); winst("3 s later"); u.ShowWindow(hw,9); time.sleep(0.5); SI.bring_to_front(); time.sleep(1); winst("restored"); grab("w2")
    combo(0x12,0x0D); time.sleep(3); winst("Alt+Enter"); grab("w3"); combo(0x12,0x0D); time.sleep(3); winst("Alt+Enter again"); grab("w4"); show("row",o4.value(r,o4.mode_row(r))); pic("w5")
finally:
    o4.pick(r,o4.mode_row(r),was0); o4.shut(r); g.run("call static:UnityEngine.Screen SetResolution %s %s %s"%(size[0],size[1],size[2].lower()),"wait 2"); winst("put back"); show("mode",o4.value(r,o4.mode_row(r))); o4.shut(r)
    show([l[22:200] for l in r.said(mk).splitlines() if re.search("orderless|isplay mode|window style",l)][-10:],errs(mk),round(time.time()-t0))
