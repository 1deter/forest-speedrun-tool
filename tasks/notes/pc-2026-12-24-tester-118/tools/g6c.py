from g6 import *
import json; A,B=json.load(open(D6+"/ref.json"))
rs("zz-f2",B,"f2full",True); S("f_f2full",w=900)
R(["select zz-f1","restart zz-f1"]); time.sleep(91); show("92 s",st("x2")); rs("zz-f1",A,"f1burnt")
