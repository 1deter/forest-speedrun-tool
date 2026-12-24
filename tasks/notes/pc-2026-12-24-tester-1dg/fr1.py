"""fr1.py rec | round <tag> <n>: T-2010 2. One run: 1,100 m on foot (62 s), then 15 s at 1,600 m off"""
from zl import *
FT="static:ForestOverlay.Game.FrameTimer"
def spot():
    open(os.path.join(SEG,"zz-fr.txt"),"w").write("[segment]\nid       = zzf\nname     = zzf\ncategory = zz\nspawn    = 650 95.05 -693 270 0\nstart    = box 650 95 -693 3 60 3\nend      = box 600 95 -760 3 200 10\n"); R(["call %s.Reload"%PR])
gy=lambda x,y:float(re.search(r"returned (-?[\d.]+)",R(["call static:Zp1 Gy %s %s"%(x,y)])).group(1))
def spk(l,extra=()):
    t=R(["call %s Spikes"%FT,"get static:UnityEngine.Time frameCount"]+list(extra)); s=re.search(r'returned "(.*?)"',t,re.S); s=s.group(1) if s else t[-300:]
    print("  %-30s %s | f%s"%(l,re.sub(r"\s+"," ",s)[:420],re.findall(r"frameCount = (\d+)",t)),flush=True)
w=sys.argv[1]
if w=="rec":
    probe(); cheat(); spot(); y=gy(-950,-693)+2.4; R(["tab close","go zzf","wait 3","select zzf"]); m=mark()
    z("call static:Zp1 Go -450 -693 18",show=False); time.sleep(63); T=G(M+"._timer.Run.Recorder.Elapsed"); R(["tp -950 %.1f -693 90"%y]); time.sleep(15); print("T far",T,P())
    R(["tp 600 95 -740 180","wait .7"]); z("call static:Zp1 Go 600 -760 20",show=False); time.sleep(2.5); since(m,"finished|aborted"); open("fr1.txt","w").write(T)
else:
    tag=sys.argv[2]; n=int(sys.argv[3]); T=float(open("fr1.txt").read()); R(["set %s SpikeMs 22"%FT])
    for i in range(n):
        m=mark(); print("== %s round %d"%(tag,i+1),flush=True); R(["go zzf","wait 3","select zzf","call %s Spikes"%FT]); 
        R(["call %s.ToggleReplayCamera"%M]); time.sleep(4); spk("WATCH, 4 s"); print("   on",on())
        seek(T+2); time.sleep(4); spk("jump to 1600 m",["get camera Transform.position"]); 
        seek(.5); time.sleep(4); spk("jump back"); play(); t0=time.time(); time.sleep(58); spk("58 s of playing, 1,000 m"); print("   T",G(M+"._clock.T"),"cam",G("camera Transform.position"))
        seek(T+5); time.sleep(4); spk("jump to 1600 m playing")
        R(["call %s Spikes"%FT]); esc(); time.sleep(.6); spk("ESC, 0.6 s"); 
        for k,(x,zz) in enumerate(((560,-600),(640,-560),(700,-650),(620,-720))): z("call static:Zp1 Go %d %d 7"%(x,zz),show=False); time.sleep(14.5)
        spk("60 s after ESC, walking"); since(m,"far views|xception|not all|asked again")
