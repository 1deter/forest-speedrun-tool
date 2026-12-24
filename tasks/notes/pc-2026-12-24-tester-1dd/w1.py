from b import *
PR=M%"practice"; U=M%"update"
def held(line,pics=None,s=2.0):
    ty(line); dn(ENT); time.sleep(s)
def ch(): return G(U+"._confirmSwitch")
def lg(p,pat): R(["wait 2.1"]); print("\n".join("   "+l[:200] for l in log(p,pat)))
tab(); shut()
def A():
    p=pos(); held("update"); print("A held: box",ch(),"alive",bool(R(["echo hi"]))); up(ENT); sh("w1"); key(ESC); time.sleep(.3); print("esc: box",ch(),"tab",OPEN()); sh("w2")
    # Updates open: typed over it
    held("tool run"); print("tool held: box",ch()); up(ENT); sh("w3"); key(ESC); time.sleep(.3); print("esc: box",ch(),"tab",OPEN())
    cmd("tool practice","w4"); tab(); held("tool run"); print("tool from game: box",ch()); up(ENT); key(ESC); time.sleep(.2); key(ESC); time.sleep(.3); print("box",ch(),"tab",OPEN()); tab()
    lg(p,r"ommand line: (ran|not)|xception|pdate|rofile")
def C():
    p=pos(); i=[l for l in spots() if "one'" in l][0].split()[0]; R(["select "+i,"tp 645 95.05 -690 45","wait .6"])
    held("starthere Type one"); print("C held: state",G(PR+"._selected.StartState"),"line",G(CLM+".PanelOpen")); up(ENT); sh("w5"); key(ENT); time.sleep(3); print("again:",G(PR+"._selected.StartState")[:14]); sh("w6")
    cmd("duplicatespot Type one"); R(["tp 655 95.05 -670 0","wait .4"]); key("13",.1); time.sleep(3); print("R:",P())
    lg(p,r"ommand line: (ran|not)|xception|Restart|start state")
def D():
    p=pos(); B("edit Type timed"); click(1685,221); time.sleep(.4); sh("w7"); print("box",G(PR+"._confirm.Open")); cmd("edit Type one"); sh("w8"); print("box",G(PR+"._confirm.Open")); 
    B("edit Type timed"); click(1638,531); time.sleep(1); sh("w9"); cmd("deletespot Type timed",twice=True); sh("w10"); print(len(spots("Type timed"))); key(ENT); time.sleep(.3); key(ESC); time.sleep(.3); tab()
    lg(p,r"ommand line: (ran|not)|xception|one editor|deleted")
def E():
    p=pos(); cmd('rebind abort run "keypad 5"'); R(["restart zzn","wait .5"]); dn("11"); time.sleep(.7); up("11"); time.sleep(.3); key("4C",.8); sh("w11")
    ty('rebind abort run "mouse 0"','w12'); key(ENT); time.sleep(.2); esc(2); shut()
    cmd("rebind abort run shift+f6"); R(["restart zzn","wait .5"]); dn("11"); time.sleep(.7); up("11"); time.sleep(.3); dn("2A"); time.sleep(.05); key("40",.8); up("2A")
    lg(p,r"ommand line: (ran|not)|xception|Run '")
def F():
    RM=M%"practicerun"; CV="get static:TheForest.Utils.LocalPlayer IsInCaves"
    for d in ("0.6","2.0"):
        p=pos(); R(["restore q3surf","wait .8","tp 598.94 69.11 940.89 104","wait 4","axis Vertical 1 2.5","wait 2.7"]); a=P()
        R(["press Take","wait "+d,'call %s.Execute "watch zz state" false'%CLM,"wait 2.8"]); on=G(RM+"._camOn"); sh("w13"); key(ESC); time.sleep(.4); b=P(); off=G(RM+"._camOn"); time.sleep(2.6); sh("w14")
        print("F",d,"watch",on,"after esc",off,a,b,P(),R([CV])[-60:].split("\n")[0],R([CV]).split(" = ")[1][:6]); 
        R(["axis Vertical -1 .6","wait .8"]); print("  walks",P()); lg(p,r"xception|MoveWatch|Replay camera|not put|runner back")
def G2():
    p=pos(); B("edit Type three (copy)"); click(1685,221); time.sleep(.4); print("box",G(PR+"._confirm.Open"),len(spots())); cmd("hud speed","w7"); print("after `hud speed`+Enter: box",G(PR+"._confirm.Open"),len(spots()),"line",G(CLM+".PanelOpen")); esc(2); shut(); tab()
    B("edit zz save two (copy)"); click(1638,531); time.sleep(1); cmd("deletespot zz save two (copy)","w8",twice=True); print("zones:",len(spots("zz save two (copy)"))); key(ENT); time.sleep(.3); tab(); shut()
    lg(p,r"ommand line: (ran|not)|xception|deleted")
for s in sys.argv[1]: {'G':G2}.get(s) and G2() or (s!='G' and globals()[s]())
if N: sheet("W",c=3,w=640)
