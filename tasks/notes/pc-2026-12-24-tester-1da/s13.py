import s12; from s12 import *
TG="call %s.ToggleReplayCamera"%RM; FC="call BepInEx_Manager OverlayPlugin._host._modules[debugview].ToggleFreeCam"; E="get %s AnimControl.enteringACave"%LP
def key():
    spot("zzr","zz door run","598.94 69.11 940.89 104 0","598.94 69.11 940.89 1.5 4 1.5","612.5 68 938.4 1.6 4 2"); reload()
    D=["restore q3surf","wait .5","go zzr","wait 1.5","axis Vertical 1 2.5","wait 2.7","press Take"]
    go("a run through the door",D+["wait 6.4","axis Vertical 1 .6","wait 1","player"],pat=PX+"|finished")
    for fc in (0,1): go("replay key, freecam %d"%fc,D+["wait .6"]+[FC]*fc+["wait .1",TG,"get %s._camOn"%RM,E,"wait .8","shot u%d"%fc,"wait 5"]+[FC]*fc+["wait .5","player",HELD,CAVES],pat=r"xception|MoveWatch|ended|Replay camera|Freecam|refus")
SI=["restore q3surf","wait 1",'axis "Mouse Y" -5 0.6',"wait .7","tp 1263.2 3.4 1543.4 120","wait .3","press Take"]
def swi():
    for d,n in (("1","s1"),("3.5","s2")): go("swim door "+d,SI+["wait "+d,"player",E]+SW+["shot %sx"%n,"restore q3surf","wait 1","player"]+SW+["shot "+n,HELD,"axis Vertical 1 .4","wait .6","player"])
    go("swim in by hand",SI+["wait 9","player",CAVES,E]+SW+["shot s3"]); sheet(["u0","u1","s1x","s1","s2x","s2","s3"],"V",3,560)
if __name__=="__main__":
    for f in sys.argv[1:]: globals()[f]()
