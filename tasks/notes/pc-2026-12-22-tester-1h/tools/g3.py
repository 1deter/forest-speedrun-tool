from fly import *
b=open("BASE").read(); PR="BepInEx_Manager OverlayPlugin._host._modules[practice]"
if isOn(): key("4A")
R(["restart "+b,"wait .4"]); key(SC["p"]); key("3C"); time.sleep(.5); key(ESC,.1); time.sleep(.5); print("freecam after F2 + ESC: open",OPEN(),"freecam",G("%s._freeCamOn"%M)); 
if G("%s._freeCamOn"%M)=="True": key(SC["p"])
R(["restart "+b,"wait .6"]); p=os.path.getsize(q.LOG); dn("11"); time.sleep(.7); up("11"); time.sleep(.3); S("run1",(1900,0,2560,300),w=640); key("4A"); time.sleep(.4); S("run2",(1900,0,2560,300),w=640); print("timed attempt then noclip:",isOn(),log(p,"oclip|Run '"))
flyto(440,85,-10); p=os.path.getsize(q.LOG); print("F7"); key("41"); time.sleep(1.5); print(isOn(),P(),log(p,"oclip|Run '|Restart|unbound"))
nc(); flyto(440,95,-10); a=P(); p=os.path.getsize(q.LOG); R(["call %s.QuickSaveSpot"%PR]); t=[P() for i in range(6)]; time.sleep(1); print("save spot in flight:",a,t[0],t[-1],"noclip",isOn()); sid=G("%s._selected.Id"%PR); print(sid); S("sv",w=800)
key("4A") if False else None
print(log(p,"oclip|apture|Saved|spot"))
dn("11"); time.sleep(.3); up("11"); print("flies on",isOn(),P()); key(ESC); open("SID","w").write(sid.strip('"'))
