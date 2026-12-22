from die import *
def post(l):
    time.sleep(.5); S(l,w=900,wait=.6); at(l); a=P(); dn("11"); time.sleep(.5); up("11"); time.sleep(.2); print("  time",re.findall(r"= (\S+)",R(ST)),"walked",a,"->",P(),"paused menu",G("static:TheForest.Utils.Scene HudGui.PauseMenu.activeSelf"))
if __name__=="__main__":
    p=os.path.getsize(q.LOG)
    key("4A"); S("cap-nc",w=700); 
    key(ESC); S("cap-pause",w=700); R(["tab views","wait .3"]); S("cap-views",w=700); cl(280,304); hot("1D",SC["a"]); typ("440 81 -10"); key(ENT); post("cap-go")
    print("\n".join(log(p,"oclip|Teleport|eath|PauseEntry|xception"))[:1800])
