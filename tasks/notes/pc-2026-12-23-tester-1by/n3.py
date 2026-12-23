"""n3.py: the live gate's leaf before, in and after WATCH; then the gate opened by hand and the same again. Doors too."""
from ra import *
j=json.load(open("../out/n1.json")); f=j["f"].replace("\\","/")
RB=["get %s WallDoor._targetRb.rotation.eulerAngles"%h for h,_ in doors()]
def st(l): print(l,re.findall(r"= (\([^)]*\))",val(q([GA]+RB))))
def w(l,n):
    st(l+" before"); q([]) if 0 else None
    print(ask("~Rep Watch %s %s"%(f,j["spot"]))[:60]); time.sleep(1.2)
    for t in (7.6,10.5,0.82,33.2,62.8): 
        q(["~Rep At %.2f FirstPerson 1"%t,"wait .3","shot n3_%s%d"%(l,int(t)),"wait .05"]); st("%s at %.1f"%(l,t))
    say(["~Rep Stop","wait 1"]); st(l+" after")
w("shut",0)
q(["tp 663.9 95.3 -693.8 270 0","wait .6","press Take 4","wait 1.8"]); st("gate by hand")
q(["tp 633.2 95.2 -690.6 270 5","wait .4","axis Vertical 1 .7","wait .9","tp 648.4 95.2 -685.6 270 5","wait .4","axis Vertical 1 .7","wait 1.5","tp 650 95.3 -693 0 0","wait 1"])
w("open",0)
o=Image.new("RGB",(5*320,2*180))
for r,l in enumerate(("shut","open")):
    for c,t in enumerate((7,10,0,33,62)): o.paste(Image.open(BR+r"\n3_%s%d.png"%(l,t)).convert("RGB").resize((320,180)),(c*320,r*180))
o.save("../out/n3.jpg",quality=80)
