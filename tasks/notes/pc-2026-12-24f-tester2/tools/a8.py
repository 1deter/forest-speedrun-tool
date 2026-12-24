from n import *
M=P+" OverlayPlugin._host._modules[practicerun]"; m=t.log.mark(); ST="get %s._timer.Status"%M
def say(k,*l):
    r=go(*l,q=True,timeout=90); print("#",k,[str((b.lines or [b.error])[-1])[-150:] for b in r if b.error or b.cmd.startswith(("get","newspot","spots","restart","setend"))],flush=True)
ID="s-df0f352fb43c"
(D/"spot.txt").write_text(ID)
say("2 run","tab close","restart "+ID,"axis Vertical 1 1","wait 1.2",ST,"shot g4",*typ("do abort run"),ST,"shot g5")
say("5 finish","restart "+ID,"axis Vertical 1 1.5","wait 2",ST,*typ("do manual split"),"wait .6",ST,"shot g6")
say("4 cmp",*typ("do next comparison"),"shot g7")
say("list",f2,"wait .8","shot g8",f2,"wait .4")
pic(*["g%d"%i for i in range(1,9)],cols=3,w=640)
print("\n".join(notes(m)[-40:]))
