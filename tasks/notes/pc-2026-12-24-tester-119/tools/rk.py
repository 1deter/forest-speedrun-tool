"""rk.py: Release files, no bridge: real input (NOINPUT away), pictures of the game's window. rk.py <step> ...: x,y click / k:SC key / w:S wait / s:name shot"""
import os,sys,time
os.environ["RK"]="1"
from nc import *
import win,ctypes
sys.path.insert(0,W+r"\scripts"); import sendinput as I
from PIL import ImageGrab,Image
SH=os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),"shots")
NO=os.path.join(os.path.dirname(os.path.abspath(__file__)),"NOINPUT")
def box(): h=I._game_window(); return win.info(h)[2:6]
def grab(): return ImageGrab.grab(box(),all_screens=True)
def shot(n,w=960):
    im=grab().convert("RGB"); s=im.size; im.resize((w,im.height*w//im.width)).save(SH+"/%s.jpg"%n,quality=88); return s
def front():
    if os.path.exists(NO): raise SystemExit("NOINPUT")
    for _ in range(12):
        if I.game_focused(): return
        I.bring_to_front(); time.sleep(.3)
    raise SystemExit("no focus")
def click(x,y):
    front(); I.point_at(x,y); time.sleep(.15); I.mouse(0,0,0,2); time.sleep(.06); I.mouse(0,0,0,4); time.sleep(.3)
def key(sc,hold=.06): front(); I.key(int(sc,16),False); time.sleep(hold); I.key(int(sc,16),True); time.sleep(.2)
if __name__=="__main__":
    print(box())
    for a in sys.argv[1:]:
        if a[:2]=="w:": time.sleep(float(a[2:]))
        elif a[:2]=="k:": key(a[2:])
        elif a[:2]=="s:": print(a,shot(a[2:]))
        elif a[:2]=="m:": front(); I.point_at(*map(int,a[2:].split(",")))
        else: click(*map(int,a.split(",")))
