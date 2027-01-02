# the hole from 9.65 m before the floor's middle; the sticks finished; two platforms and what they can hold
g.run(P_("Stand",636,-721.6,0),"wait 1.2",*S.tilt(12)); show(me(),ln(P_("Make","FloorHole"),"wait 1",GH+".transform.position")); r.shot("a3-h0"); show(ln("press Build 3","wait 1.5",GH)); r.shot("a3-h1"); show("holes",ln("get #-126780 FloorArchitect._holes.Count"))
show(ln(P_("Build",660,-712,4),"wait 1.5")); g.run(P_("Stand",660,-717,0),"wait 1.2",*S.tilt(0)); r.shot("a3-re")
for X in (636.0,650.0): show(up("Platform",X,-745.0,half=2))
show([(h,p) for h,p in S.nearest(r,"StructureAnchor",120)][:12]); g.run(P_("Stand",643,-758,0),"wait 1.2"); r.shot("a3-pl")
def sheet4(o,ns):
    s_=Image.new("RGB",(1200,338*((len(ns)+1)//2)))
    for k,n in enumerate(ns): s_.paste(Image.open(r.folder/(n+".png")).convert("RGB").resize((600,338),Image.LANCZOS),(k%2*600,k//2*338))
    s_.save("C:/ForestCopies/s32-%s.jpg"%o,quality=82)
sheet4("a3",["a3-h0","a3-h1","a3-re","a3-pl"])
