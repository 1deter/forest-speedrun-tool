# film.py <run> <view> <speed index> <secs> <name> <t0>... : plays WATCH from t0 and grabs the screen meanwhile; a sheet of steady frames
exec(open("C:/ForestCopies/t97/rr.py").read())
import ctypes,sendinput as si; from ctypes import wintypes; from PIL import ImageGrab, ImageDraw
N,V,sp,secs,nm=sys.argv[1],sys.argv[2],int(sys.argv[3]),float(sys.argv[4]),sys.argv[5]; ck="%s._clock"%S.runner(r); m0=mark()
if not X.on(r): S.show(r,N)
S.view(r,V); pt=wintypes.POINT(0,0); si.bring_to_front(); ctypes.windll.user32.ClientToScreen(si._game_window(),ctypes.byref(pt)); print("client at",pt.x,pt.y)
CAM=__import__("os").environ.get("CAM")
for t0 in map(float,sys.argv[6:]):
    if X.get(r,"_clock.Paused")!="True": run("call %s.TogglePause"%ck)
    run("set %s.SpeedIndex %d"%(ck,sp),"set %s.T %.3f"%(ck,t0),"set %s._camSnap true"%S.runner(r),"wait 0.4",*(["call %s._replayCam.Place %s"%(S.runner(r),CAM)] if CAM else []),"wait 0.2","call %s.TogglePause"%ck)
    ta=X.get(r,"_clock.T"); fr=[]; a=time.time()
    while time.time()-a<secs: fr.append((time.time()-a,ImageGrab.grab((pt.x,pt.y,pt.x+1920,pt.y+1080)).resize((960,540))))
    tb=X.get(r,"_clock.T"); run("call %s.TogglePause"%ck); print("t0 %.1f: clock %s at the first grab, %s at the end, %d pictures"%(t0,ta,tb,len(fr)),flush=True)
    d_=Path("C:/ForestCopies/t97/film/%s-%g"%(nm,t0)); d_.mkdir(parents=True,exist_ok=True)
    for i,(t,im) in enumerate(fr): im.save(d_/("%03d.jpg"%i),quality=88)
    json.dump([t for t,_ in fr],open(d_/"t.json","w"))
print([l[:200] for l in said(m0,"Replay actors","xception","[Error","[Warning")])
