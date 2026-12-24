"""WATCH and record flames: raw.py <id> <json> <out>"""
import sys; ARGX=sys.argv[1:]; sys.argv=["fa","x"]
from fa import *; import z as Z, json, shutil
OU="C:/ForestCopies/t70/out"; ID_,J,O=ARGX; S,EV=json.load(open(OU+"/%s.json"%J)); m0=Z.mark()
R_("tab close","select "+ID_,"restart "+ID_,"waitidle 30",timeout=60); Z.cmpbest(); Z.watch(); R_("set %s %s._camView FirstPerson"%(P,M)); q("Rec %s/%s.txt 0.1"%(OU,O)); Z.seek(0); Z.play(); D=float(str(Z.g(Z.C+".Duration")).split()[0])
for n,at in S:
    while Z.T()<at-.03: time.sleep(.01)
    R_("shot r%s_%s"%(J,n))
while Z.T()<D-.4: time.sleep(.05)
R_(F+"Stop"); N=["r%s_%s"%(J,n) for n,_ in S]; shots(OUT,N)
for n in N: shutil.move(str(OUT/(n+".png")),OU+"/"+n+".png")
Z.since(m0,"xception|flame|burn|fire|Warning"); Z.sheet([x for n,_ in S for x in("fa_"+n,"r%s_%s"%(J,n))],"cmp_%s.jpg"%J,480,4)
