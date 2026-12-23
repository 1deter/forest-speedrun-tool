from q1a import *
print(R(["restart s-28a000000008","waitidle 20"])[-150:]); key("11",.15)
o(); t("set timer "); C("m0"); x(); o(); t("set opacity"); C("m1"); x(); ns.extend(["m0","m1"])
ru("set timer backdrop 80","m2"); x(); ru("help set","m3"); x()
ru("open edit hud","m4"); click(75*1920/480.,38*1920/480.); time.sleep(.4); N("m5"); ns.append("m5"); cl0(); ru("set timer backdrop 69","m6"); x(); LG(); sh_("q1b")
