from bk import *
w=re.findall(r"^(#-?\d+)  ",R(["type WeatherSystem"]),re.M)[0]; t=time.time()
while time.time()-t<60 and "Raining" not in G("%s WeatherSystem.State"%w): time.sleep(1)
print("rain",G("%s WeatherSystem.State"%w),"%.0f s"%(time.time()-t))
open(os.path.join(SEG,"zz-rain.txt"),"w").write("[segment]\nid       = zzr\nname     = zzr\ncategory = zz\nspawn    = 650 95.05 -693 270 0\nstart    = box 650 95 -693 3 60 3\nend      = box 600 95 -693 3 200 30\n"); R(["call %s.Reload"%PR,"go zzr","wait 2","select zzr"]); m=mark()
z("call static:Zp1 Go 635 -693 20",show=False); R(["wait 1","tp -940 147 -704 0"]); print("at base",G(M+"._timer.Run.Recorder.Elapsed")); time.sleep(22); R(["shot rr"])
r=objs("RainCollector",60)[0][0]; print("water in the run",G("%s RainCollector._source._amount"%r),"weather",G("%s WeatherSystem.State"%w))
R(["tp 635 95 -693 270","wait .7"]); z("call static:Zp1 Go 597 -693 20",show=False); time.sleep(3); since(m,"finished|aborted")
