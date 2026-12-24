from t import *
def fin(i,pts=((436,80,-14),(436,80,-3),(436,80,8))):
    """a clean finish by F7 + teleports"""
    p=pos(); Q("restart "+i); key("11",.1); time.sleep(.2)
    for a in pts: R(["tp %g %g %g"%a,"wait .5"])
    time.sleep(.8); return L(p,"finished|Loaded|BEST|best|saved")[-700:]
if __name__=="__main__":
    print(fin("zc1")); S("fin",w=900)
    open(os.path.join(SEG,"zz-zplain.txt"),"w").write("[segment]\nid       = zplain\nname     = zz plain\ncategory = zz\nspawn    = 430.00 78.60 -8.00 0.00 0.00\n")
    R(["call %s.Reload"%PM,"go zplain","wait .5","select zc1","tab Practice","wait .6"]); u(367,169,"u5")
