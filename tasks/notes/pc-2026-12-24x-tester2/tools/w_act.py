from ob import *
"""w_at.py <view> <t>...: pictures of the replay at times"""
from PIL import Image,ImageDraw
M="OverlayPlugin._host._modules[practicerun]"; C=M+"._clock"; n=[]; m=t.log.mark()
R("set %s %s._replayActionsCfg.Value true"%(P,M),"set %s %s._replaySplitsCfg.Value true"%(P,M)); R("set %s %s._camView %s"%(P,M,ARG[0]))
for i,a in enumerate(ARG[1:]):
    k="wa%d"%i; R("set %s %s._camSnap true"%(P,M),"set %s %s.T %s"%(P,C,a),"set %s %s.Paused true"%(P,C),"set %s %s._tuck._until 9999999"%(P,M),"wait .7","shot "+k); n.append(k)
shots(Path(D+"shots"),n); c=3; S=Image.new("RGB",(c*640,-(-len(n)//c)*360))
for i,k in enumerate(n):
    im=Image.open(D+"shots/%s.png"%k).convert("RGB").resize((640,360),Image.LANCZOS); ImageDraw.Draw(im).text((10,60),ARG[1+i],fill="yellow"); S.paste(im,(i%c*640,i//c*360))
S.save(D+"shots/s.jpg",quality=85); print("\n".join(l[25:220] for l in t.log.since(m).splitlines() if re.search("xception|rror",l))[-800:])
