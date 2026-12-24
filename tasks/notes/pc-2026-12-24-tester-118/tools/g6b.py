from g6 import *
import json; A,B=json.load(open(D6+"/ref.json")); g=lambda n:[l.split("|",1)[1] for l in open(D6+"/%s.txt"%n) if l.startswith("food 566")]
R(["restart zz-f1","wait 26"]); show("26 s",st("x1")); print(g("x1")); rs("zz-f1",A,"f1cooked"); print(g("f1cooked1")); S("f_ck",w=900)
rs("zz-f1",A,"f1full",True); print(g("f1full1")); print(P())
