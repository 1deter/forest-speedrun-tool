from cl import *
import urllib.request as U
def ctl_(p): return U.urlopen("http://127.0.0.1:8767/ctl/"+p,timeout=10).read().decode()
SX=MD%"srcsend"
def box(): R(["srcbox cat1test/val1test 668.5 Hard"]); time.sleep(.6)
def lg(p,pat="SrcSend|xception"): time.sleep(2.1); print(L(p,pat,30,260))
def C2(n): S(n,crop=(560,230,1360,640),w=560,wait=.1)
V1="https://www.youtube.com/watch?v=aaaaaaaaaa1"; V2="https://www.youtube.com/watch?v=bbbbbbbbbb2"; V3="https://www.youtube.com/watch?v=cccccccccc3"; V4="https://www.youtube.com/watch?v=dddddddddd4"
DEL="E053"
def paste(s): sc(s); ctl("2F"); time.sleep(.2)
def runs():
    import json; d=json.loads(ctl_("runs")); return d
def kx(sc=0x53,hold=.05):
    front()
    for u_ in (0,2):
        i=I.INPUT(type=1); i.ki=I.KEYBDINPUT(0,sc,8|1|u_,0,0); I.user32.SendInput(1,I.ctypes.byref(i),I.ctypes.sizeof(I.INPUT)); time.sleep(hold)
    time.sleep(.2)
def ids(): return [(r["id"],r["videos"]["links"][0]["uri"][-6:],r["status"]["status"]) for r in runs()["runs"]]
