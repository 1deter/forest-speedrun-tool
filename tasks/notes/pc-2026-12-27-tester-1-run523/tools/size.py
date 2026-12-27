import sys,ctypes,time; sys.path.insert(0,'scripts'); import e2e, sendinput as s
from ctypes import wintypes
g=e2e.Game()
def nums(tag):
    h=s._game_window(); c=wintypes.RECT(); w=wintypes.RECT(); s.user32.GetClientRect(h,ctypes.byref(c)); s.user32.GetWindowRect(h,ctypes.byref(w)); st=s.user32.GetWindowLongW(h,-16)&0xffffffff
    print("%-34s Screen %s x %s full %s | client %d x %d | window %d x %d at %d,%d | style %08x"%(tag,*[g.get("static:UnityEngine.Screen",n) for n in("width","height","fullScreen")],c.right,c.bottom,w.right-w.left,w.bottom-w.top,w.left,w.top,st),"| borderless",g.get(e2e.PLUGIN,g.mod("displaymode")+"._borderless.Value"),flush=True)
def setres(w,h): g.run("call static:UnityEngine.Screen SetResolution %d %d false"%(w,h),"wait 2",errors_ok=True)
def mouse(x,y):   # client pixels; where Unity says the pointer is
    s.bring_to_front(); s.point_at(x,y); time.sleep(.4)
    m=g.get("static:UnityEngine.Input","mousePosition"); print("  pointer at client",(x,y),"-> Unity",m,flush=True); return m
