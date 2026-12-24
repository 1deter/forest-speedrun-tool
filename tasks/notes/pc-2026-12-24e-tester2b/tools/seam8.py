"""seam8.py a|b|c : T-2094 item 8, own things in the start state of the spot"""
import sys; w=sys.argv[1]; sys.argv=["x","none"]
from hold import *
CL="OverlayPlugin._host._modules[commandline]"; TG="call static:TheForest.Utils.LocalPlayer Inventory.TogglePauseMenu"; L=Tail(); n=[]
cmd=lambda s:print("  /",s,said(R_('call %s %s.Execute "%s" true'%(P,CL,s),"wait .3")[0])[:80])
def zones(n): R_("call static:Zq1 Snap %s/z_%s.txt"%(f.as_posix(),n)); return {l.split("|")[0]:l.split("|")[1:3] for l in (f/("z_%s.txt"%n)).read_text().splitlines()}
def shot(k): R_("shot "+k,"wait .15"); n.append(k)
def wait_on(v=True):
    for _ in range(60):
        if on_()==v: return True
        time.sleep(.25)
    print("   ! camera is not",v)
def end(tag,a,za):
    time.sleep(1); e=st(tag+"_e"); print("  before / after, camera",on_()); diff(a,e); zb=zones("e"); print("   zones differ",sum(za.get(k)!=v for k,v in zb.items()),"of",len(zb)); shot(tag+"_after"); time.sleep(5); q=st(tag+"_f"); print("  5 s on"); diff(e,q)
R_(*CH,"tab close","select "+ID)
if w=="a":
    R_("restore e2e-own","waitidle 40","wait 1",timeout=60); dll(); ready(); a=st("A_a"); za=zones("a"); watch(); R_(*to(16),"wait 4"); shot("A_play"); R_(TG,"wait 1"); shot("A_menu")
    from tint import click,D; R_(click('"HudGui/PauseMenu/Panel - Main/Button - Options"'),"wait 1"); shot("A_opt"); time.sleep(20); shot("A_opt20"); b=st("A_b"); print("  in the menu after 20 s"); diff(a,b)
    for _ in range(3):
        if "True" in str(G.get("static:TheForest.Utils.LocalPlayer","IsInPauseMenu")): R_("press Esc","wait .8")
    shot("A_closed"); print("T",G.get(P,C+".T")); esc(); wait_on(False); end("A",a,za)
if w=="b":
    R_("restart "+ID,"wait 1.5",timeout=60); dll(); a=st("B_a"); za=zones("a"); cmd("watch e2e hold"); wait_on(); R_("set %s %s._camView FirstPerson"%(P,M),*to(58),"wait 5"); shot("B_play"); b=st("B_b"); print("  in it"); diff(a,b)
    R_("restart "+ID,"wait 1.5",timeout=60); wait_on(False); end("B",a,za)
if w=="c":
    R_("restart "+ID,"wait 1.5",timeout=60); dll(); a=st("C_a"); za=zones("a"); cmd("watch e2e hold"); wait_on(); R_(*to(58),"wait 2"); shot("C_play"); cmd("do watch comparison run"); time.sleep(1); wait_on(); cmd("compare last"); time.sleep(2); print("run",G.get(P,M+"._camOn"),"T",G.get(P,C+".T")); shot("C_switched"); b=st("C_b"); diff(a,b); esc(); wait_on(False); end("C",a,za)
sheet(n,"seam_%s.jpg"%w,w=800,c=2); logs_(L)
