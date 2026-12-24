from g10 import *
tag=sys.argv[1]; spot=sys.argv[2]; p=os.path.getsize(q.LOG)
R(["go "+spot,"wait 1.5","tab close"]); print("KEEP",R(["call static:An8 Keep"]).split("returned")[-1][:30]); put(); R(["wait .5","call static:An8 Keep"]); ats("lb_,deer,rabbit,squirrel"); print("before",A("Get")[:300])
A("Zero"); R(["call %s.ToggleReplayCamera"%PM,"wait .1"])
for _ in range(20):
    if on(): break
    time.sleep(.1)
print("camOn",on(),"view",G(PM+"._camView")); time.sleep(.5); print("open ",A("Get"))
free(690,110,-693); R(["set %s.Paused true"%CK]); print("free paused",frames(300)); S(tag+"f",w=900); trace(tag+"_free")
R(["set %s.Paused false"%CK]); VIEW("FirstPerson"); print("view",G(PM+"._camView"),"T",G(CK+".T")); print("eyes playing",frames(300)); print("T",G(CK+".T"),"paused",G(CK+".Paused")); trace(tag+"_eyes"); S(tag+"e",w=900)
VIEW("Free"); print("free playing",frames(100)); print("held",G("static:ForestOverlay.Game.ReplayAnimals Count"))
A("Zero"); esc(); print("after ESC",A("Get")); print("same",A("Same"),"| all:",R(["call static:An8 Cmp"]).split("returned")[-1].split("\n")[0][:300]); 
a=R(["call static:An6 List 40"]); time.sleep(2.5); b=R(["call static:An6 List 40"]); print("moved list differs",a.split(";",1)[-1]!=b.split(";",1)[-1])
print("\n".join(log(p,"live animals|xception|oaded|not kept")[-8:]))
