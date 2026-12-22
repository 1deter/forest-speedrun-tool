"""title.py <n>: item 2, WATCH 't17 cave' at the title, god mode off; health / god / camera polled to 8 s after its end"""
import b,sys,time,re
n=sys.argv[1]; P="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
Q=["call static:RD%sHf Hp"%n,"get static:Cheats GodMode","get %s._camOn"%P,"get %s._timer.Status"%P,"player"]
b.show(b.run("get static:Cheats GodMode\ntab Practice\nselect s-17a000000002\nwait 1\ncall static:RD%sTi Pick 0\nwait 0.6\nshot t0\nwait 0.3\ncall static:RD%sTi Enter\nwait 1\nshot t1"%(n,n),40))
t0=time.time(); k=2; on=None
while time.time()-t0<75:
    try: r=b.run("\n".join(Q+["shot t%d"%k]),45)
    except SystemExit: print("no answer"); continue
    t=[" ".join(x for x in l if not x.startswith("ok (") and "__done" not in x)[-90:] for c,l in r[:5]]
    print("%.1f t%d"%(time.time()-t0,k)," | ".join(t)); k+=1; now="True" in t[2]
    if now and on is None: on=time.time()
    if on and time.time()-on>11 and now: b.run("call %s.ToggleReplayCamera"%P); print("ENDED"); on=time.time()+1e6; end=time.time()
    if on and on>1e6+t0 and time.time()-end>8: break
    time.sleep(1.2)
