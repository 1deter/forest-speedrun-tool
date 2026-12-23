"""act.py: real mouse / keys into copy 3's game only (physical pixels of the client = the shot's pixels). Lines on stdin:
hover x y | click x y [left|right|middle] | here [left|right|middle] (no move) | wheel n | key <scan hex> [hold] | down <scan> | up <scan> | type <scan,scan> | sleep s | size w h | b <bridge line>
Every mouse press first checks: my window in front, the cursor inside my client area and over my window. Focus, cursor put back after."""
import ctypes,ctypes.wintypes as wt,sys,time,importlib.util
ctypes.windll.shcore.SetProcessDpiAwareness(2)
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\great-napier-e284aa\scripts"; sys.path.insert(0,W)
import sendinput as S, b
u=S.user32; pid=int(open(r"C:\ForestCopies\x3\out\pid.txt").read())
DU={"left":(2,4),"right":(8,16),"middle":(0x20,0x40)}
def hwnd():
    h=S._game_window(); assert h and S._owner(h)==pid,"not my window"; return h
def rect(h):
    r=wt.RECT(); u.GetClientRect(h,ctypes.byref(r)); p=wt.POINT(0,0); u.ClientToScreen(h,ctypes.byref(p)); return p.x,p.y,r.right,r.bottom
def ok(h):
    for _ in range(4):
        if ok1(h): return True
        time.sleep(.15); S.bring_to_front(); time.sleep(.15)
    p=wt.POINT(); u.GetCursorPos(ctypes.byref(p)); print("  front pid",S._owner(u.GetForegroundWindow()),"cursor",p.x,p.y,"over pid",S._owner(u.WindowFromPoint(p)),"mine",pid,rect(h)); return False
def ok1(h):
    p=wt.POINT(); u.GetCursorPos(ctypes.byref(p)); x,y,w,t=rect(h); at=u.WindowFromPoint(p)
    return u.GetForegroundWindow()==h and x<=p.x<x+w and y<=p.y<y+t and S._owner(at)==pid
def size(w,t):
    h=hwnd(); r=wt.RECT(0,0,w,t); u.AdjustWindowRect(ctypes.byref(r),u.GetWindowLongW(h,-16),False); u.SetWindowPos(h,0,40,40,r.right-r.left,r.bottom-r.top,0x14); time.sleep(.5); q=rect(h); o=wt.RECT(); u.GetWindowRect(h,ctypes.byref(o)); u.SetWindowPos(h,0,40,40,o.right-o.left+w-q[2],o.bottom-o.top+t-q[3],0x14); time.sleep(.8); print("client",rect(h))
def run(text):
    h=hwnd(); fg=u.GetForegroundWindow(); c=wt.POINT(); u.GetCursorPos(ctypes.byref(c)); front=False
    def f():
        nonlocal front
        if u.GetForegroundWindow()!=h: S.bring_to_front(); time.sleep(.25)
        front=True; return u.GetForegroundWindow()==h
    try:
        for l in text.splitlines():
            a=l.split()
            if not a or a[0][0]=="#": continue
            k=a[0]
            if k=="b": b.show(b.run(l.strip()[2:],60))
            elif k=="sleep":
                t0=time.time()
                while time.time()-t0<float(a[1]):
                    time.sleep(.02)
                    if front and u.GetForegroundWindow()!=h: print("LOST FOCUS during sleep to pid",S._owner(u.GetForegroundWindow())); time.sleep(max(0,float(a[1])-(time.time()-t0))); break
            elif k=="size": size(int(a[1]),int(a[2]))
            elif not f(): print("NOT IN FRONT, skipped:",l)
            elif k in("hover","click"):
                x,y,w,t=rect(h); X,Y=int(a[1]),int(a[2])
                if not(0<=X<w and 0<=Y<t): print("outside",l); continue
                u.SetCursorPos(x+X,y+Y); time.sleep(.12)
                if k=="click":
                    if not ok(h): print("REFUSED",l); continue
                    d=DU[a[3] if len(a)>3 else "left"]; S.mouse(0,0,0,d[0]); time.sleep(.07); S.mouse(0,0,0,d[1]); time.sleep(.15)
            elif k=="here":
                if not ok(h):
                    x,y,w,t=rect(h); u.SetCursorPos(x+w//2,y+t//2); time.sleep(.1)
                if not ok(h): print("REFUSED",l); continue
                d=DU[a[1] if len(a)>1 else "left"]; S.mouse(0,0,0,d[0]); time.sleep(.07); S.mouse(0,0,0,d[1]); time.sleep(.2)
            elif k=="wheel":
                if not ok(h): print("REFUSED",l); continue
                for _ in range(abs(int(a[1]))): S.mouse(0,0,120 if int(a[1])>0 else -120,0x800); time.sleep(.08)
            elif k in("key","type"):
                for s in a[1].split(","): S.key(int(s,16),False); time.sleep(float(a[2]) if len(a)>2 and k=="key" else .07); S.key(int(s,16),True); time.sleep(.15)
            elif k=="look":
                if not ok(h): x,y,w,t=rect(h); u.SetCursorPos(x+w//2,y+t//2); time.sleep(.1)
                if not ok(h): print("REFUSED",l); continue
                for _ in range(20): S.mouse(int(a[1])//20,int(a[2])//20,0,1); time.sleep(.02)
            elif k in("down","up"): S.key(int(a[1],16),k=="up")
            else: print("?",l)
    finally:
        if front:
            t1=u.GetWindowThreadProcessId(u.GetForegroundWindow(),None); t2=ctypes.windll.kernel32.GetCurrentThreadId()
            u.SetCursorPos(c.x,c.y); u.AttachThreadInput(t2,t1,True); u.SetForegroundWindow(fg); u.AttachThreadInput(t2,t1,False)
if __name__=="__main__": run(sys.stdin.read())
