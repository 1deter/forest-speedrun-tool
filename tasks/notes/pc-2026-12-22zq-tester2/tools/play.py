"""play.py: waits for copy 2's Unity start dialog and presses its Play! (BM_CLICK), then waits for the game window"""
import click,ctypes as C,ctypes.wintypes as W,time
u=click.u;t0=time.time()
def kids(h):
    L=[]
    @C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
    def f(c,_):
        b=C.create_unicode_buffer(80);u.GetWindowTextW(c,b,80);L.append((c,b.value));return True
    u.EnumChildWindows(h,f,0);return L
while time.time()-t0<40:
    try: h,p=click.window()
    except AssertionError: time.sleep(.5);continue
    k=[c for c,n in kids(h) if n.startswith("Play")]
    if k: u.PostMessageW(k[0],0xF5,0,0);print("Play! pressed, pid",p);break
    r=W.RECT();u.GetClientRect(h,C.byref(r))
    if r.right>1000: print("game window up already",r.right);break
    time.sleep(.5)
