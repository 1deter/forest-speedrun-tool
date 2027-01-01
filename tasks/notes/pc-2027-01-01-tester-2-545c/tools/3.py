import ctypes,importlib.util
sp=importlib.util.spec_from_file_location("si",str(e2e.ROOT/"scripts"/"sendinput.py")); si=importlib.util.module_from_spec(sp); sp.loader.exec_module(si)
U=ctypes.WinDLL("user32"); U.LoadKeyboardLayoutW.restype=ctypes.c_void_p; U.GetKeyboardLayout.restype=ctypes.c_void_p; U.GetForegroundWindow.restype=ctypes.c_void_p
U.PostMessageW.argtypes=[ctypes.c_void_p,ctypes.c_uint,ctypes.c_void_p,ctypes.c_void_p]; U.GetWindowThreadProcessId.argtypes=[ctypes.c_void_p,ctypes.c_void_p]
def ks(sc,up=False,ext=False):
    i=si.INPUT(); i.type=1; i.ki=si.KEYBDINPUT(0,sc,8|(2 if up else 0)|(1 if ext else 0),0,0); U.SendInput(1,ctypes.byref(i),ctypes.sizeof(i))
L.open_line(r); r.real("hover",0,500,500); h=U.GetForegroundWindow(); lay=lambda: hex((U.GetKeyboardLayout(U.GetWindowThreadProcessId(h,None)) or 0)&0xffffffff)
was=lay(); uk=U.LoadKeyboardLayoutW("00000809",0); U.PostMessageW(h,0x50,0,uk); time.sleep(.5); show("layout",was,"->",lay())
k=r.mark()
def ag(sc):
    ks(0x38,ext=True); time.sleep(.08); ks(sc); time.sleep(.08); ks(sc,True); time.sleep(.05); ks(0x38,True,True); g.run("wait 0.3")
for sc in (0x12,0x05,0x1e): ag(sc); show(hex(sc),"text",repr(g.get(e2e.PLUGIN,g.mod("commandline")+"._s.Edit.Text")),"open",OPEN())
pic("3-altgr"); show([l[:160] for l in r.said(k).splitlines() if "ommand" in l and "Bridge" not in l][:5],errs(k))
L.close(r); U.PostMessageW(h,0x50,0,int(was,16)); time.sleep(.5); show("layout back",lay())
