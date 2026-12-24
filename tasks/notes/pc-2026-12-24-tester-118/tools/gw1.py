from g2n import *
def shotbird(tag):
    lp("An8")
    for k in("lb_","goose"):
        r=Z("call static:An8 Pin %s 1.5 0.1 0 false 0"%k)
        if "none" not in r: break
    R(["wait .4"]); S(tag,w=800); print(tag,r,Z("call static:An8 EndOf")[:220]); R(["call static:An8 Un"])
def begin():
    R(["call static:An8 Un"]); open_("e2e-hitC","650 95.4 -693",(690,110,-693)); esc(); R(["wait .5"]); print(Z("call static:An8 Keep"))
    R(["call %s.ToggleReplayCamera"%PM,"wait 1.5"]); print("on",on()); return os.path.getsize(q.LOG)
def end(p,tag):
    print("on",on(),Z("call static:An8 Cmp")); print("\n".join(l[:200] for l in log(p,"live animals|drawn again|xception|eplay camera")[-6:])); R(["tp 650 95.4 -693 270","wait 1"]); shotbird(tag)
if __name__=="__main__":
    lp("An8"); p=begin(); R(["restart e2e-hitC","wait 1"]); print("== RESTART"); end(p,"wR")
    R(["call %s.Reload"%PM]) if 0 else None
    print(R(["capture zzcap"])[-300:]); p=begin(); print(R(["restore zzcap","wait 1"])[-250:]); print("== Quick load"); end(p,"wQ")
    join(["wR","wQ"],"wx",620)
