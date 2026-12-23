"""wv.py <pic> <spot> <index> [end key hex]: WATCH from Practice > TIMES by its row, then with posted keys: chase, free view flown with W, SPACE pause, ESC; shots and camera places"""
import b,key,click,sys,time,subprocess,re
pic,spot,ix=sys.argv[1:4]; h,_=click.window(); n=open("n.txt").read().strip(); R="call static:RD%s"%n; P="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
def br(t,w=40):
    for c,r in b.run(t,w):
        x=" / ".join(y for y in r if not y.startswith("ok (") and "__done" not in y)
        if c.startswith(("call","get","player")) or "rror" in x: print(c[-34:],"|",x.split("returned ")[-1][-330:])
CAM="get %s._camOn\nget camera Transform.position"%P
br("set static:Cheats GodMode true\ntab Practice\nselect %s\nwait .8\n%sTi Pick %s\nwait .5\nshot w0\nwait .3\n%sTi Enter\nwait .5\nwaitidle 25\nwait 1.5\nshot w1\nwait .2\n%s"%(spot,R,ix,R,CAM))
br(R+"Rep View Free\nwait .6\n"+CAM); key.hold(h,0x57,1.0); br(CAM+"\nshot w2\nwait .2"); key.hold(h,0x44,.6); br(CAM)
br(R+"Rep State"); key.key(h,0x20); br("wait .2\n"+R+"Rep State\nwait 1\n"+R+"Rep State\nshot w3\nwait .2"); key.key(h,0x20); br("wait .5\n"+R+"Rep State")
key.key(h,0x1b); br("wait 1.5\nwaitidle 25\n"+CAM+"\nplayer\naxis Vertical 1 .8\nwait 1.1\nplayer\nshot w4\nwait .2")
subprocess.run([sys.executable,"img.py","../out/"+pic,"800","w0","w1","w2","w3","w4"])
