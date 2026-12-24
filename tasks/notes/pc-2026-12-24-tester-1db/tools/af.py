"""af.py on|off: step 7: ESC at the far end; trees at the watcher and at the runner's last place, at once, 1 s, 5 s"""
import sys,subprocess; from bk import *
v={"on":"true","off":"false"}[sys.argv[1]]
z("call static:System.Reflection.Assembly LoadFrom "+O+"/../zw/out/Zw1.dll","set %s._probe._allTypes null"%BR,"call %s._probe._typeCache.Clear"%BR,show=False)
print(subprocess.run([sys.executable,"ld0.py"],capture_output=True,text=True).stdout.strip().split("\n")[-1]); R(["set static:Cheats GodMode true","set static:Cheats NoEnemies true"])
z("call static:Zt1 Arm "+v,"call static:Zu1 Arm "+v,show=False); R(["go zzr","wait 4","select zzr"])
rt=lambda *l:re.findall(r'returned "(.*?)"',z(*l,show=False))
def look(n): print(n,"| runner's place:",rt("call static:Zs1 Left -940 -704 80","call static:Zt1 Looks %s/../z10/af.txt -940 -704 80"%O),"| watcher:",rt("call static:Zt1 Looks %s/../z10/af.txt 650 -693 80"%O,"call static:Zs1 Left 650 -693 80"))
near="call static:Zw1 Near 650 -693 200"; print("before",rt(near)); look("before"); R(["shot af0"])
watch(); play()
while float(G(M+"._clock.T"))<18: time.sleep(.2)
print("far",G("camera Transform.position"),rt(near)); R(["call static:Zw1 Log true","call %s.ToggleReplayCamera"%M,"shot af1"]); look("at once"); time.sleep(1); look("1 s"); time.sleep(4); look("5 s"); R(["shot af2"]); print("LOG",rt("call static:Zw1 Log false"))
