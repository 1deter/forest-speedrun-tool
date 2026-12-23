"""mvw.py x y: move my game's window (client size kept)"""
from h import *
from h import _u
import win
h=I._game_window(); print(_u.GetSystemMetrics(0),_u.GetSystemMetrics(1),win.info(h)[1:]); _u.SetWindowPos(h,0,int(sys.argv[1]),int(sys.argv[2]),0,0,0x15); time.sleep(.3); print(win.info(h)[1:])
