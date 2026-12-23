import subprocess,sys,time
from setg2 import *
say(["set BepInEx_Manager OverlayPlugin._host._modules[runtimer]._recordActors.Value true","call static:UnityEngine.SceneManagement.SceneManager LoadScene TitleScene","wait 1"])
for i in range(40):
    if "TitleSceneMain" in val(q(["type TitleScreen"])): break
    time.sleep(.5)
time.sleep(1); t0=time.time(); print(subprocess.run([sys.executable,"load.py","5"],capture_output=True,text=True).stdout[-200:],time.time()-t0)
subprocess.run([sys.executable,"ldr.py",N],capture_output=True)
say(["set static:Cheats GodMode true","set static:Cheats NoEnemies true","type BuildingHealth 60","type MultiItemRack 90","player"],900)
for i in range(30):
    if "rror" not in val(q(["restart "+S])): break
    time.sleep(1)
say(["waitidle 20","wait 1","player"])
