from wt import *
import z; z.PRE="pn"
p=pos(); ck(110,305); time.sleep(.7); st("OVERLAY"); 
if not has_watch(): ck(630,247); time.sleep(.4)
ck(773,510); time.sleep(2.2); st("WATCH from pause"); key("0F"); time.sleep(.6); st("TAB"); key(ESC); time.sleep(1.5); st("ESC")
key(ESC); time.sleep(.9); st("ESC again"); ck(110,242); time.sleep(.9); st("CONTINUE"); a=P(); dn("11"); time.sleep(.5); up("11"); print("walk",a,P()); L(p,"|ause"); sheet(3)
