# the replay of it in both views, ESC, the own sled where it was, pushed again
own=slp(); mk=S.show(r,"t1214-sled-m"); ns=["held","pushing","let-go","behind"]
for si in ("FirstPerson","ThirdPerson"): S.beside(r,o4_,ns,"one sled, before him while pushed",sight=si,tag=si,crop=None)
x.leave(r); g.run("wait 2"); show("own before",own,"after ESC",slp(),"sleds",len(S.nearest(r,"activateSledPush",200)),errs(mk))
h,at=S.nearest(r,"activateSledPush",60)[0]; g.run(BB.ALL.probe("Stand",at[0]-1.5,at[2],90),"wait 0.8","call %s activateSledPush.enableSled"%h,"wait 1.8",errors_ok=True); a_=slp(); g.run("axis Vertical 1 2","wait 2.2"); c_=slp(); g.run("press Take","wait 1"); show("pushed again",a_,c_,slp())
for o,q in (("sa",["run-"+n for n in ns]),("sb",["FirstPerson-"+n for n in ns]),("sc",["ThirdPerson-"+n for n in ns])): sheet(o,q,4,".png")
a=[Image.open(r.folder/(q+".jpg")) for q in ("sa","sb","sc")]; s_=Image.new("RGB",(1900,0+sum(int(i.height*1900/i.width) for i in a))); y=0
for i in a: i=i.resize((1900,int(i.height*1900/i.width))); s_.paste(i,(0,y)); y+=i.height
s_.save(r.folder/"s.jpg",quality=85)
