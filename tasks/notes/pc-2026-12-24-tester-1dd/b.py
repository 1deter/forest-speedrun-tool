"""b.py: the command line by bridge (no real input): B("line","pic",twice) types it into the session and presses its Enter"""
import os; NOI=os.path.join(os.path.dirname(os.path.abspath(__file__)),"NOINPUT")
from k import *
M="BepInEx_Manager OverlayPlugin._host._modules[%s]"
CL="call "+CLM
def opened():
    if G(CLM+".PanelOpen")!="True": R([CL+".Toggle","wait 0.1"])
def B(line,n=None,twice=False,after=.5,mid=None,enter=True):
    opened(); t=R([CL+'._s.Type "%s"'%line.replace('"','\\"'),"wait 0.15"])
    if "rror" in t or "no match" in t: print("TYPE?",t[-300:])
    if mid: sh(mid)
    if enter:
        R([CL+".Enter false","wait 0.2"])
        if twice: R([CL+".Enter false","wait 0.2"])
    R(["wait %s"%after])
    if n: sh(n)
def shut():
    if G(CLM+".PanelOpen")=="True": R([CL+".Toggle","wait 0.1"])
def tab(n="close"): R(["tab "+n,"wait 0.3"])
def rows(): return R(["get "+CLM+"._s.Edit.Text"])
