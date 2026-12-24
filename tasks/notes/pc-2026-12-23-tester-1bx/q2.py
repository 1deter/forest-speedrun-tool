from q1a import *
A=sys.argv[1]
OC=lambda: G("static:UnityEngine.Camera main.useOcclusionCulling")
if A=="4":
    for i,l in enumerate(["game goto Armsy","game goto player","scioneyeadaption off","allowasync off"]): ru(l,"h%d"%i); time.sleep(.4); print("   at",P()); x()
    LG("Game console:"); sh_("q2_4")
if A=="6":
    for i,l in enumerate(["birds off","checkday","listitems","lightingtimeofdayoverride noon"]): ru(l,"i%d"%i); x()
    LG("Game console:"); print("occ before",OC())
    for i in (4,5): ru("toggleocclusionculling","i%d"%i); print("occ",OC()); x()
    LG("Game console:"); sh_("q2_6")
if A=="8":
    o(); t("bind "); C("j0"); time.sleep(.1)
    print("rows",R(["fields %s"%S_])[:1800]); x()
    ns.append("j0"); ru("bind up help","j1"); x(); ru("unbind up","j2"); x()
    sc("﻿give rope 1"); o(); ctl("2F"); time.sleep(.3); C("j3"); ns.append("j3"); print("text",ascii(T())); e(); time.sleep(.4); N("j4"); ns.append("j4"); x()
    LG(); sh_("q2_8")
