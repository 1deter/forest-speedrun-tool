from g6 import *
if __name__=="__main__":
    def e(tag):
        n=len(st("b")); front(); time.sleep(.4); centre(); key("12",1.2); time.sleep(1); S(tag,w=700); a=st("c"); print(tag,n,"->",len(a),"focus",I.game_focused(),flush=True)
    e("k1"); R(["select "+SP,"restart "+SP,"wait 1"]); e("k2ctl")
    R(["restart "+SP,"wait 1"]); wopen(); seek(12,True); R(["wait .5"]); esc(); R(["wait .5"]); e("k3replay"); sheet(["k1","k2ctl","k3replay"],"g5f",3,460)
