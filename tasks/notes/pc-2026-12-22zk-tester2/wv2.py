"""wv2.py <pic> <spot> <row> : WATCH from TIMES, the four views (a shot each), SPACE held in the middle and on again, ESC, walk; then the zone editor flown with W, ESC, walk"""
import b,key,click,sys,time,subprocess
pic,spot,ix=sys.argv[1:4]; h,_=click.window(); R="call static:RD610"; P="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"; Z="BepInEx_Manager OverlayPlugin._host._modules[zoneeditor]"
def br(t,w=40):
    for c,r in b.run(t,w):
        x=" / ".join(y for y in r if not y.startswith("ok (") and "__done" not in y)
        if c.startswith(("call","get","player")) or "rror" in x: print(c[-34:],"|",x.split("returned ")[-1][-200:])
br("set static:Cheats GodMode true\ntab close\nrestart %s\nwaitidle 20\nwait .5\ntab Practice\nselect %s\nwait .8\n%sTi Pick %s\nwait .4\n%sTi Enter\nwait .3\nwaitidle 25\nwait .7"%(spot,spot,R,ix,R))
key.key(h,0x20); br("wait .1\n"+R+"Rep State\nwait .6\n"+R+"Rep State\nshot w0\nwait .2")
N=["w0"]
for i,v in enumerate(("FirstPerson","ThirdPerson","Free")): br(R+"Rep View %s\nwait .5\nshot w%d\nwait .15"%(v,i+1)); N.append("w%d"%(i+1))
key.key(h,0x20); br("wait .4\n"+R+"Rep State"); key.key(h,0x1b)
br("wait .8\nwaitidle 25\nget %s._camOn\nplayer\naxis Vertical 1 .6\nwait .8\nplayer\ntab Practice\nwait .3\n%sTi Zone %s\nwait .5\nget camera Transform.position"%(P,R,spot))
key.hold(h,0x57,.7); br("get camera Transform.position\nshot w4\nwait .2"); key.key(h,0x1b)
br("wait .5\nget %s._active\nget camera Transform.position\naxis Vertical 1 .6\nwait .8\nplayer\nshot w5\nwait .2"%Z)
subprocess.run([sys.executable,"img.py","../out/"+pic,"900"]+N+["w4","w5"])
