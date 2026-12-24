from s10 import *
def sw():
    c=[]
    for x in ("1263.2 3.4 1543.4 120","1480.4 3.2 66.2 120","-732.2 43.4 156.6 120"): c+=["tp "+x,"wait .3","player","press Take","wait 1","player","get %s AnimControl.enteringACave"%LP,"shot v%d"%len(c)]
    t=bridge(c); print("\n".join(raw(t)),re.findall(r"ingACave = (\w+)",t)); print([l for l in c if "shot" in l])
def key():
    spot("zzr","zz door run","598.94 69.11 940.89 104 0","598.94 69.11 940.89 1.5 4 1.5","640 60 940 2 2 2"); reload()
    TG="call %s.ToggleReplayCamera"%RM; FC="call BepInEx_Manager OverlayPlugin._host._modules[debugview].ToggleFreeCam"
    E="get %s AnimControl.enteringACave"%LP
    for fc in (0,1):
        go("replay key in a door's walk, freecam %d"%fc,["restore q3surf","wait .5","go zzr","wait 2","axis Vertical 1 2.5","wait 2.7","press Take","wait .6"]+[FC]*fc+["wait .1",TG,"get %s._camOn"%RM,E,"wait 1","shot u%d"%fc,"wait 4.4"]+[FC]*fc+["wait .5","player",HELD,CAVES],pat=PX+"|REPLAY|ree ?cam|abort")
if __name__=="__main__":
    for f in sys.argv[1:]: globals()[f]()
