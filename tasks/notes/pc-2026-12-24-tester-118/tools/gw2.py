from gw1 import *
import subprocess
lp("An8"); p=begin(); R(["call static:UnityEngine.SceneManagement.SceneManager LoadScene TitleScene"]); t=time.time()
while time.time()-t<40:
    time.sleep(.5)
    try:
        if re.search(r"#-?\d+  TitleSceneMain",R(["type TitleScreen"],20)): break
    except SystemExit: pass
time.sleep(1); S("ti",w=700); h=re.search(r"(#-?\d+)  TitleSceneMain",R(["type TitleScreen"])).group(1); R(["call %s TitleScreen.OnLoad"%h,"wait 1"]); S("sl",w=700)
print("\n".join(l[:200] for l in log(p,"live animals|drawn again|xception|eplay camera: off")[-6:])); print("%.0f s"%(time.time()-t))
