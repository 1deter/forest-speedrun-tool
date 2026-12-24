import sys; sys.argv=["x"]
from fw import *
import fa
ID="e2e-burnB"; at=json.loads((OUT/"at2.json").read_text()); L=Tail()
if not on_(): R_(F+"Clear","tab close","select "+ID); watch()
print(on_(),G.get(P,C+".Duration"),said(R_("call static:ForestOverlay.Game.SoundProbe Begin")[0])[:20])
part=os.environ.get("PART","a"); rng=(8,37) if part=="a" else (37,63)
mk=[(n,T) for n,T in at if rng[0]<T<rng[1]]; k=play("w2"+part,rng[0]+.2,rng[1],[T+.25 for n,T in mk])
(OUT/("snd_w2%s.txt"%part)).write_text(said(R_("call static:ForestOverlay.Game.SoundProbe Report","call static:ForestOverlay.Game.SoundProbe End")[0]))
from PIL import Image,ImageDraw
o=Image.new("RGB",(len(mk)*480,540)); d=ImageDraw.Draw(o)
for i,(n,T) in enumerate(mk):
    o.paste(Image.open(OUT/("fa_"+n+".png")).convert("RGB").resize((480,270)),(i*480,0)); o.paste(Image.open(OUT/(k[i]+".png")).convert("RGB").resize((480,270)),(i*480,270)); d.text((i*480+200,5),n,fill="red")
o.save(OUT/("cmp_%s.jpg"%part),quality=78); logs_(L)
