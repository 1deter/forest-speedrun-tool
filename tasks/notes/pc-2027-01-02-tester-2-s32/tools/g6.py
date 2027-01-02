# does E take the crane each time, and hold: 4 times with no load between, 4 times each after a RESTART
def stt(): return ln("get %s CraneTrigger._state"%c)[0].split("=")[-1].strip()[:6]
def once():
    onc(); a_=stt(); g.run("axis Vertical 1 .6","wait .7"); b1=stt(); y_=me()[1]; g.run("press Take 3","wait .6"); return a_,b1,y_,stt(),me()[2]
show("no load",[once() for _ in range(4)]); o=[]
for _ in range(4): g.run("restart e2e-s32-cr","wait 1.5",timeout=60); o.append(once())
show("after RESTART",o)
