"""modes.py W H part: every mode's key row at W x H; positions scaled by k (1920x1080 = 1)"""
from rbar import *
from hv2 import *
W_,H_,part=int(sys.argv[1]),int(sys.argv[2]),sys.argv[3]; k=float(sys.argv[4]) if len(sys.argv)>4 else H_/1080.; t="%d_%d_"%(W_,H_); wd=2560
F=r"C:/Users/user/AppData/Local/Temp/claude/s/330516723209/scratchpad/t44/runs/20261223_170854_42.275.run.fpk"
def Sh(n): print(n,S(t+n,None,wd))
if part=="res": R(["tab close"]); RES(W_,H_); import h; print(h._mine()); R(["tab practice","select s-28a000000008","wait .6"]); click(735*k,296*k); pt(W_/2,H_*.8); Sh("tab")
if part=="zone": click(float(sys.argv[5]),float(sys.argv[6])); time.sleep(1.2); Sh("zone"); key(ESC); time.sleep(.6)
if part=="cam":
    R(["tab close","wait .4"]); key(SC["p"]); time.sleep(1); Sh("cam1"); front()
    for _ in range(4): I.mouse(0,0,120,0x800); time.sleep(.2)
    time.sleep(.3); Sh("cam2"); key(SC["p"]); time.sleep(.5)
if part=="hud": R(["tab practice","wait .5"]); click(float(sys.argv[5]),float(sys.argv[6])); time.sleep(1); pt(W_/2,H_*.6); Sh("hud"); key(ESC); time.sleep(.5); Sh("after"); 
if part=="find": R(["tab close","wait .4"]); key("35"); time.sleep(.4); typ("open"); time.sleep(.3); pt(W_/2,H_*.9); Sh("find"); key(ESC)
if part=="rep":
    q_=R(["tab close","restart s-28a000000008","waitidle 20","wait .6","call static:RD722 Rep Watch"],60) if 0 else R(["tab close","restart s-28a000000008","waitidle 20","wait .6"],60)
    sys.path.insert(0,r"..\..\t44\tools"); print(R(["call static:RD722Rep Watch %s s-28a000000008"%F])[-300:]); time.sleep(1.2)
    click(W_/2,H_/2,"right"); time.sleep(.4); pt(W_/2,H_/2); Sh("rp1"); key("39"); Sh("rp2"); key("2F"); time.sleep(.5); Sh("rf2"); key("39"); time.sleep(.3); Sh("rf1"); print(state()); key(ESC); time.sleep(1)
