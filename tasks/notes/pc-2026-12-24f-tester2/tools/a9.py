from n import *
M=P+" OverlayPlugin._host._modules[practicerun]"; m=t.log.mark(); ON="get %s._camOn"%M; WO="get %s.PanelOpen"%W
def say(k,*l):
    r=go(*l,q=True,timeout=90); print("#",k,[str((b.lines or [b.error])[-1])[-90:] for b in r if b.error or b.cmd.startswith("get")],flush=True)
say("prefix",*typ("watch Test one",False,"h1"))
say("quoted",*typ('watch "Test one"'.replace('"',"'"),False,"h2"))
G.run("call %s.Toggle"%CL,"wait .3",'call %s._s.Type "watch Test"'%CL,"wait .3","shot h3","wait .2","call %s._s.Move 1"%CL,"call %s._s.Accept"%CL,"wait .3","shot h4","wait .2","call %s.Enter false"%CL,"wait .6","shot h5",errors_ok=True)
say("watch run",*typ("watch T57 run"),"wait 3",ON,WO,"shot h6")
say("in replay",*typ("do restart from checkpoint"),ON,"shot h7","set %s._camOn true"%M if 0 else "wait .1","call %s.ToggleReplayCamera"%M,"wait 1",ON)
say("over menu",f2,"wait .6",*typ("watch T57 run"),"wait 3",ON,WO,"shot h8","call %s.ToggleReplayCamera"%M,"wait 1",ON)
pic(*["h%d"%i for i in range(1,9)],cols=3,w=640); print("\n".join(notes(m)))
