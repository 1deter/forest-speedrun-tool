from g6 import *
import json
R(["restart "+SP,"wait 1"]); kill(); show("empty",st("e")); print(put(0)); R(["wait 2.4"]); mkspot("zz-f1"); A=st("A"); show("Take A",A)
put(1); R(["wait 2.4"]); mkspot("zz-f2"); B=st("B"); show("Take B",B); json.dump([A,B],open(D6+"/ref.json","w"))
R(["wait .3"]); S("f_B",w=900)
rs("zz-f1",A,"f1a")            # raw, the second taken off
rs("zz-f1",A,"f1b")
kill(); rs("zz-f1",A,"f1eaten")
put(2); R(["wait .5"]); rs("zz-f1",A,"f1second")
kill(); rs("zz-f2",B,"f2gone"); rs("zz-f2",B,"f2again")
