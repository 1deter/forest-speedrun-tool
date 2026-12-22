"""t1139.py <probe n> <tag>: title -> Slot 4 with a RESTART while the scene loads, 0.1 s and 3 s after the player exists, and one after the load"""
import b,sys,re,time,os
w=sys.argv[3] if len(sys.argv)>3 else "0.2"; n,tag=sys.argv[1:3]; L="call static:RD"+n+"Ld "; SP="s-16a000000001"; LOG=r"C:\ForestCopies\2\BepInEx\LogOutput.log"; pos=os.path.getsize(LOG); st="get static:TheForest.Utils.LocalPlayer Transform"
t=" ".join(x for _,l in b.run("type TitleScreen",30) for x in l); h=re.search(r"#-?\d+",t).group(0)
b.show(b.run("%sOn %s\ncall %s TitleScreen.OnLoad\nwait 1\ncall %s TitleScreen.OnSlotSelection 4\nwait %s\n%sNote title-restart\nrestart %s\nshot T%s"%(L,tag,h,h,w,L,SP,tag),60))
t0=time.time()
while time.time()-t0<60:
    if "'player'" in " ".join(x for _,l in b.run(st,40) for x in l): break
    time.sleep(.05)
b.show(b.run("wait 0.1\n%sNote restart-0.1\nrestart %s\nwait 0.2\nshot A%s\nwait 2.6\n%sNote restart-3\nrestart %s\nwait 0.2\nshot B%s"%(L,SP,tag,L,SP,tag),60))
while time.time()-t0<60:
    if "= False" in " ".join(x for _,l in b.run("get static:ForestOverlay.Game.GameLoading Now",40) for x in l): break
    time.sleep(.3)
b.show(b.run("wait 2\nshot C%s\nplayer\n%sNote restart-after\nrestart %s\nwaitidle 30\nwait 1.5\nshot D%s\nplayer\n%sOff"%(tag,L,SP,tag,L),60))
for l in open(LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"Restart '|Exception|Error",l): print(l[:220])
