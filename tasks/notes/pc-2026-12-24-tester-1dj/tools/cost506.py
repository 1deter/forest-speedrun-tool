"""cost506.py <tag> [watch]: a run beside ~26 burning plants: frame times before, at and after the light; then WATCH"""
from h import *
tag=sys.argv[1]; X,Y,Z=-109.44,62.0,1029.58; ID="zz506cost"; RT="BepInEx_Manager OverlayPlugin._host._modules[runtimer]"; RW="BepInEx_Manager OverlayPlugin._host._modules[practice]"
D=os.path.dirname(q.DIR); p0=os.path.getsize(q.LOG)
open(D+"/segments/zz506.txt","w").write("[segment]\nid       = %s\nname     = zz506 cost\ncategory = e2e\nspawn    = %.2f %.2f %.2f 0.00 0.00\nstart    = zone %.2f %.2f %.2f 3.00\nend      = zone %.2f %.2f %.2f 3.00\nsplit    = Finish\n"%(ID,X,Y,Z,X,Y+40,Z,X,Y+90,Z))
FR="get static:UnityEngine.Time frameCount"; TM="get static:UnityEngine.Time realtimeSinceStartup"; SPK=q.SPK
def series(label,n,step=1,pre=()):
    L=list(pre)+[FR,TM]
    for _ in range(n): L+=["wait %s"%step,FR,TM]
    t=R(L+[SPK],n*step+60); v=[float(x) for x in re.findall(r"(?:frameCount|realtimeSinceStartup) = ([\d.]+)",t)]; f=v[0::2]; s=v[1::2]
    print("%-14s ms/frame %s"%(label," ".join("%.2f"%(1000*(s[i+1]-s[i])/(f[i+1]-f[i])) for i in range(len(f)-1))),"| mean %.3f"%(1000*(s[-1]-s[0])/(f[-1]-f[0])),"| >=12 ms:",re.findall(r"(\d+) ms \(frame",t[t.rfind("Spikes"):]),flush=True); return t
def plants():
    t=R(["type FireDamage 18 max=80"]); return [(a,b.split("/")[-1]) for a,b in re.findall(r"^(#-?\d+)  (.*?)  \(",t,re.M)]
R(["set static:Cheats GodMode true","set static:Cheats NoEnemies true","set static:TheForestAtmosphere Instance.TimeOfDay 20","set static:ForestOverlay.Game.FrameTimer SpikeMs 12","call %s.Reload"%RW,"tab close","tp %.2f %.2f %.2f 0"%(X,Y,Z),"wait 1.5","select "+ID])
R(["restart "+ID],60); 
for k in range(3):
    R(["wait 1","tp %.2f %.2f %.2f 0"%(X,Y+40,Z),"wait .6","tp %.2f %.2f %.2f 0"%(X,Y,Z),"wait .5"]); st=G(RT+".Run.Recorder.State")
    if "Running" in st: break
print(tag,"state",st,"RecordWorld watched",G(RT+"._worldWatched"))
time.sleep(1.5); pl=plants(); print("plants",len(pl)); S("c506a_"+tag,w=900)
series("calm",3); R([SPK])
series("light",5,1,["call %s FireDamage.Burn"%a for a,_ in pl])
t=R(["type FireParticle 25 max=300"]); print("flames at 5 s",len(re.findall(r"^#-?\d+ ",t,re.M)),"plants",len(plants()),re.findall(r"Count = (\d+)",R(["get static:ForestOverlay.Game.BurnWatch Plants.Count","get static:ForestOverlay.Game.BurnWatch Flames.Count"]))); S("c506b_"+tag,w=900); R([SPK])
series("burning on",6); print("burning plants left",len(plants())); R([SPK])
series("after",4); print("rec",G(RT+".Run.Recorder.Elapsed"))
R(["tp %.2f %.2f %.2f 0"%(X,Y+90,Z),"wait .8","tp %.2f %.2f %.2f 0"%(X,Y,Z),"wait .5"])
print("\n".join(x for x in log(p0,"burn|fires|finished|xception|world")[-12:])); print("plants after",len(plants()))
