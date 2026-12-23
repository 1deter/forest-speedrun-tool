import rp,act,b,time,re,quick,os,sys
P="BepInEx_Manager OverlayPlugin._host._modules[practicerun]._timer.Run.Recorder"
def tog(n): act.run("key 3c .1\nsleep .9\nhover 200 500\nwheel -10\nsleep .4\nclick 95 620\nsleep .6\nclick 741 379\nsleep .5\nb shot %s\nkey 3c .1\nsleep .5"%n)
def st():
    print("  state"," ".join(re.sub(r"  \(.*","",r[0]) for c,r in b.run("get %s.State\nget static:UnityEngine.Time timeScale\nget player Transform.position"%P,20) if c.startswith("get")))
pos=os.path.getsize(quick.LOG)
tog("v0")
b.run("restart s-81a000000001\nwaitidle 20\nwait .6\naxis Vertical 1 4.12\nwait 4.3",30)
for i in range(4): st(); time.sleep(.3)
rp.look("v1"); time.sleep(1); st(); act.run("key 11 .3\nsleep .5\nb shot v2"); st()
print("-- real W held through the finish and on")
b.run("restart s-81a000000001\nwaitidle 20\nwait .6",30); act.run("down 11\nsleep 6.2\nb shot v3\nsleep .6\nup 11"); st(); time.sleep(1); st(); rp.look("v4")
tog("v5")
for l in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"Hold|first move|first input|uto-restart|Restart",l) and "Bridge" not in l: print("LOG",l[24:260])
