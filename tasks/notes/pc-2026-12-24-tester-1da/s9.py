import s8; from s8 import *
def c1():
    go("cave 5 on foot, tp to cave 1, out by its door, WATCH",["restore q3cave2","wait 1","axis Vertical 1 1","wait 1","tp 75.2 82.2 653.44 90","wait 2","axis Vertical 1 0.5","wait .7","player","shot o0","press Take","wait .6"]+W1+["shot o1","wait 1",HELD,CAVES])
SW=["get %s CamFollowHead.smoothLock"%LP,"get %s Buoyancy.ignoreOceanTriggers"%LP]
def c5():
    for d,n in (("1","s1"),("3.5","s2")):
        go("swim door "+d,["restore q3surf","wait 1"]+SW+["tp 680.21 47.6 403.24 104","wait 2.5","player","shot %sx"%n,"press Take","wait "+d,"player","restore q3surf","wait 1","player"]+SW+["shot "+n,HELD,"axis Vertical 1 .4","wait .6","player"])
def c5b():
    go("swim door by hand",["restore q3surf","wait 1","tp 680.21 47.6 403.24 104","wait 2.5","press Take","wait 8","player",CAVES]+SW+["shot s3"])
    sheet(["o0","o1","s1x","s1","s2","s3"],"P",3,560)
if __name__=="__main__":
    for f in sys.argv[1:]: globals()[f]()
