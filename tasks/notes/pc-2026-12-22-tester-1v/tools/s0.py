from bw import *
t=R(["set BepInEx_Manager OverlayPlugin._host._modules[displaymode]._borderless.Value false","wait .5","call static:UnityEngine.Screen SetResolution 1920 1080 false","wait 1.5","call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","get static:PlayerPreferences Volume"]); print(t[-500:])
S("s0",w=900); print(rect(),P())
