exec(open("C:/ForestCopies/t97/rr.py").read()); ck="%s._clock"%S.runner(r); S.view(r,"Free")
if X.get(r,"_clock.Paused")!="True": run("call %s.TogglePause"%ck)
ims=[]
for t in (25.5,38,56.5):
    for c in sys.argv[1:]:
        b=run("set %s.T %.3f"%(ck,t),"wait 0.4","call %s._replayCam.Place %s"%(S.runner(r),c),"wait 0.4"); 
        if b[2].error: print(b[2].error)
        shot("cam"); ims.append(Image.open("C:/ForestCopies/t97/out/cam.jpg").resize((480,270)))
n=len(sys.argv)-1; s=Image.new("RGB",(480*n,810)); [s.paste(m,(i%n*480,i//n*270)) for i,m in enumerate(ims)]; s.save("C:/ForestCopies/t97/out/v.jpg")
