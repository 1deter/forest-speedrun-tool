from wn import *
a=json.load(open("na.json"))
for v in ("ThirdPerson","FreeCam"):
    try: print(v,R(["call %s.SetView %s"%(PR,v)])[-160:].split("\n")[0])
    except SystemExit as e: print(e)
    for k in ("h1","t2"): at(a[k]); S("v%s%s"%(v[0],k),w=960,wait=.05)
key(ESC); time.sleep(1.2); print(R(["find ForestOverlay_PromptPicture 200 all","find ForestOverlay_Card 200 all"])[-500:])
subprocess.run([sys.executable,"sh.py","wv","2","480","vTh1","vTt2","vFh1","vFt2"])
