"""gm.py on|off: the overlay's own god mode setting"""
from h import *
GM="BepInEx_Manager OverlayPlugin._host._modules[deathtools]._godModeCfg.Value"
def god(on): R(["set "+GM+" "+("true" if on else "false"),"set static:Cheats GodMode "+("true" if on else "false"),"wait .3"]); return G("static:Cheats GodMode")
if __name__=="__main__": print(god(sys.argv[1]=="on"))
