from hold import *
sel="get static:UICamera selectedObject"
def s(l): print(l,R([sel])[-140:-30].replace("\n"," "))
W_=(640,539)
click(*W_); time.sleep(.3); sh("q0"); s("click"); click(*W_); time.sleep(.3); sh("q1"); s("click 2")
ty("hud speed"); hold(ENT,1.3); time.sleep(.3); sh("q2"); s("after held enter")
key(ENT); time.sleep(.4); sh("q3"); s("enter"); key(ENT); time.sleep(.4); sh("q4"); s("enter 2"); sheet("G10",c=3,w=900)
