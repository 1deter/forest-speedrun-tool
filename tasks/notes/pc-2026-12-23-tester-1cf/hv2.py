"""hv2: hov(name, x, y, crop): point at (1920-space x,y), shot; helpers for hover pairs"""
from h import *
from sheet2 import grid
SCL=1.0
def pt(x,y): front(); I.point_at(int(x),int(y)); time.sleep(.12); safe()
def hov(n,x,y): pt(x,y); S(n,None,2560,.25)
