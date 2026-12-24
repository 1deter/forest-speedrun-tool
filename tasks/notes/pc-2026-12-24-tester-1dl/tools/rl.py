import subprocess,sys,time
from p507 import *
R(["call %s._timer.Abort"%M,"call static:UnityEngine.SceneManagement.SceneManager LoadScene TitleScene"]); t=time.time()
while time.time()-t<40:
    time.sleep(.5)
    try:
        if re.search(r"#-?\d+  TitleSceneMain",R(["type TitleScreen"],20)): break
    except SystemExit: pass
time.sleep(1); print(subprocess.run([sys.executable,"load.py","1"],capture_output=True,text=True).stdout[-60:].strip()); dll(); print("god",god(False),P(),"%.0f s"%(time.time()-t))
