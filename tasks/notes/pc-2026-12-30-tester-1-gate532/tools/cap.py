"""frames of the game's own window (PrintWindow: nothing that lies over it): cap.py <folder> [every s]"""
import ctypes,sys,time,os
from ctypes import wintypes as W
from PIL import Image
u=ctypes.windll.user32; g=ctypes.windll.gdi32
ctypes.windll.shcore.SetProcessDpiAwareness(2)
for f in (u.GetDC,u.FindWindowW,g.CreateCompatibleDC,g.CreateCompatibleBitmap,g.SelectObject): f.restype=ctypes.c_void_p
u.GetClientRect.argtypes=[ctypes.c_void_p,ctypes.c_void_p]; u.PrintWindow.argtypes=[ctypes.c_void_p,ctypes.c_void_p,ctypes.c_uint]
u.ReleaseDC.argtypes=[ctypes.c_void_p]*2; g.CreateCompatibleDC.argtypes=[ctypes.c_void_p]; g.CreateCompatibleBitmap.argtypes=[ctypes.c_void_p,ctypes.c_int,ctypes.c_int]
g.SelectObject.argtypes=[ctypes.c_void_p]*2; g.DeleteObject.argtypes=[ctypes.c_void_p]; g.DeleteDC.argtypes=[ctypes.c_void_p]
g.GetDIBits.argtypes=[ctypes.c_void_p,ctypes.c_void_p,ctypes.c_uint,ctypes.c_uint,ctypes.c_void_p,ctypes.c_void_p,ctypes.c_uint]
def grab(h):
    r=W.RECT(); u.GetClientRect(h,ctypes.byref(r)); w,t=r.right,r.bottom
    if w<100: return None
    d=u.GetDC(h); m=g.CreateCompatibleDC(d); b=g.CreateCompatibleBitmap(d,w,t); o=g.SelectObject(m,b)
    try:
        u.PrintWindow(h,m,3)
        import struct
        bi=ctypes.create_string_buffer(struct.pack('<IiiHHIIiiII',40,w,-t,1,32,0,0,0,0,0,0)+b'\0'*16); buf=ctypes.create_string_buffer(w*t*4)
        g.GetDIBits(m,b,0,t,buf,bi,0)
        return Image.frombuffer('RGB',(w,t),buf,'raw','BGRX',0,1)
    finally:
        g.SelectObject(m,o); g.DeleteObject(b); g.DeleteDC(m); u.ReleaseDC(h,d)
if __name__=='__main__':
    d=sys.argv[1]; ev=float(sys.argv[2]) if len(sys.argv)>2 else 1.0; os.makedirs(d,exist_ok=True)
    while not os.path.exists(os.path.join(d,'STOP')):
        t=time.time(); h=u.FindWindowW('UnityWndClass','TheForest')
        if h and u.IsWindowVisible(ctypes.c_void_p(h)) and os.path.exists(os.path.join(d,'GO')):
            try:
                im=grab(h)
                if im: im.thumbnail((1280,1280)); im.save(os.path.join(d,time.strftime('%H%M%S')+'_%d.jpg'%(time.time()%1*10)),quality=80)
            except Exception as e: print(e,flush=True)
        time.sleep(max(0.05,ev-(time.time()-t)))
