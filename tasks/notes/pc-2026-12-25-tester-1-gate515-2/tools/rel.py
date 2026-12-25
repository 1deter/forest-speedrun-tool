import sys,time,subprocess; from lab import *
import ctypes; from ctypes import wintypes
import sendinput as si
from PIL import ImageGrab
def grab(n,w=None):
    si.bring_to_front(); time.sleep(.15); h=si._game_window(); r=wintypes.RECT(); u=ctypes.windll.user32; u.GetClientRect(h,ctypes.byref(r)); p=wintypes.POINT(0,0); u.ClientToScreen(h,ctypes.byref(p))
    assert si.game_focused(); im=ImageGrab.grab((p.x,p.y,p.x+r.right,p.y+r.bottom),all_screens=True).convert('RGB')
    if n: (im.resize((w,int(im.height*w/im.width))) if w else im).save('shots/'+n+'.jpg',quality=88)
    return im
def click(x,y): si.main(['click','0.05',str(x),str(y)])
def key(s): si.main(['key','0.05',s,'0.06'])
