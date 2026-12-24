import s9; from s9 import *
def c1():
    spot("zzc","zz cave one","73.9 82.94 653.5 90 0","73.9 82.94 653.5 .5 .5 .5","60 82 653 1 1 1"); reload()
    go("Go to cave 1 after cave 5, out by its door, WATCH",["restore q3cave2","wait 1","axis Vertical 1 1","wait 1","go zzc","wait 2","axis Vertical 1 0.5","wait .7","player","press Take","wait .6"]+W1+["shot o1","wait .5",HELD,CAVES],pat=PX+"|Teleport")
TP=["tp 681.0 47 402.4 104","wait .25","player","press Take"]
def c5():
    for d,n in (("1","s1"),("3.5","s2")):
        go("swim door "+d,["restore q3surf","wait 1"]+SW+TP+["wait "+d,"player","get %s AnimControl.enteringACave"%LP]+SW+["shot %sx"%n,"restore q3surf","wait 1","player"]+SW+["shot "+n,HELD,"axis Vertical 1 .4","wait .6","player"])
def c5b():
    go("swim door by hand",["restore q3surf","wait 1"]+TP+["wait 8","player",CAVES]+SW+["shot s3"])
    sheet(["o1","s1x","s1","s2x","s2","s3"],"P",3,560)
if __name__=="__main__":
    for f in sys.argv[1:]: globals()[f]()
