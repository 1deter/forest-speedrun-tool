from cl import *
from w import openrun,watch_go
CF=os.path.join(os.path.dirname(q.DIR),"commands.txt"); cat=lambda: print("FILE",open(CF,encoding="utf-8-sig").read().splitlines()[1:])
F1="3B"
def end():
    I.point_at(1000,500); safe()
    for _ in range(40): I.mouse(0,0,(-120)&0xffffffff,0x800); time.sleep(.015)
    time.sleep(.25)
if __name__=="__main__":
    if OPEN()!="True": key("3C"); time.sleep(.4)
    R(["tab Practice","wait .3"]); u(120,344); u(368,172); ok=openrun("",344); print("run open",ok); 
    if ok:
        watch_go(t=12); time.sleep(.5); p=pos(); key(F1); time.sleep(.4); S("a8",w=600); print("F1 in the replay: menu",OPEN()); key(ESC); time.sleep(1.2); act(10)
    key(F1); time.sleep(.4); end(); u(240,257); time.sleep(.2); S("s1",w=1100); key("24"); time.sleep(.3); S("s2",w=1100); cat()
    u(240,278); time.sleep(.2); key("24"); time.sleep(.3); S("s3",w=1100); cat(); key(ESC); time.sleep(.3); print("menu",OPEN())
    LG("Replay camera: o|Hotkey|hotkey|key"); jo(["a8","s1","s2","s3"],cols=2,w=700)
