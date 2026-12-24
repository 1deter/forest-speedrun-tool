"""wo2.py: the official run watched from a spot with its id: SPLITS + ACTIONS + bar"""
from br import *; from r2b import *
import lib; from PIL import Image,ImageDraw
M="OverlayPlugin._host._modules[practicerun]"; C=M+"._clock"; CL="OverlayPlugin._host._modules[commandline]"
if "go" in sys.argv:
    if G.get(P,M+"._camOn")=="True": R_('call %s %s.EndReplayCamera "turned off" PutBack'%(P,M),"wait 1")
    e2e.segments(t,"[segment]\nid       = newgame-e2e-new-game\nname     = e2e official\ncategory = e2e\nspawn    = -578.30 130.55 1438.61 0.00 0.00\nstart    = zone -578.30 130.55 1438.61 3.00\nend      = event cave-enter\nsplit    = Finish")
    R_("tab close","select newgame-e2e-new-game","wait 1"); m=t.log.mark(); r=R_("tab close",'call %s %s.Execute "watch e2e official" true'%(P,CL),"wait 2.5"); print(r[1].lines[:2],r[1].error)
    for _ in range(30):
        if G.get(P,M+"._camOn")=="True": break
        time.sleep(.5)
    else: print("\n".join(t.log.since(m).splitlines()[-8:])[:1500]); sys.exit("WATCH not on")
A=[a for a in sys.argv[1:] if a!="go"]; S=Image.new("RGB",(1920,1080*((len(A)+1)//2)//2))
for i,a in enumerate(A):
    k="wq%d"%i; R_("set %s %s._camSnap true"%(P,M),"set %s %s.T %s"%(P,C,a),"set %s %s.Paused true"%(P,C),"set %s %s._tuck._until 9999999"%(P,M),"wait .6","shot "+k); shots(Path("C:/ForestCopies/t56"),[k])
    im=Image.open("../%s.png"%k).convert("RGB").resize((960,540),Image.LANCZOS); ImageDraw.Draw(im).text((400,60),a,fill="yellow"); S.paste(im,((i%2)*960,(i//2)*540))
S.save("../wq.jpg",quality=85)
