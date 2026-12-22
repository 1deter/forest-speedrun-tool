from ren import *
B="BepInEx_Manager OverlayPlugin._host._hud.Widgets"; k=1920/1300.; ns=[]; p=pos()
exec(open("r_5.py").read().split("ns=[]")[1].split("fresh(); rs")[0])
fresh(); click(170,400); time.sleep(.3); rs(B,"DUPLICATE clicked"); typ("abc"); time.sleep(.2); rs(B,"typed"); click(365,330); typ("abc"); rs(B,"row clicked, typed"); key("1C"); time.sleep(.4); rs(B,"ENTER"); shot("r7")
print([l[:160] for l in q.log_since(p).splitlines() if "Bridge #" not in l])
