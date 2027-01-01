WH=(1920,1080)
import io
o4=r.shared("41_game_options"); SX=lambda: [int(g.get("static:UnityEngine.Screen",q)) for q in ("width","height")]
o4.open_options(r,"display"); rw=o4.row(r,"Resolution"); o4.pick(r,rw,o4.items(r,rw)["%dx%d"%WH]); bk=lambda: None; tg="z%d"%WH[1]; g.run("wait 0.8"); show("size",SX())
try:
    r.real("hover",0.1,int(WH[0]*0.7),int(WH[1]*0.8)); g.run("wait 0.3"); r.shot(tg+"-disp")
    o4.turn(r,"controls"); f=[t[0] for t in fr(tg+"-ctl0").texts()]; show([t.text for t in f][:40])
    o4.shut(r); g.run("wait 0.5"); show("size",SX())
    for n,l in (("deaths","open settings deaths"),("keys","open settings keys"),("game","open settings game"),("world","open views")):
        m.typed(r,l); g.run("wait 0.3"); r.shot(tg+"-"+n)
    show("size at the end",SX(),[Image.open(r.folder/(tg+"-"+n+".png")).size for n in ("disp","deaths","keys","game","world")])
finally:
    g.run("tab close","wait 0.4"); o4.open_options(r,"display"); bk(); show("back",SX()); o4.shut(r)
