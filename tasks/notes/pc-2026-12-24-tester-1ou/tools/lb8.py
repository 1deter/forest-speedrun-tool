from p507 import *
print("text",repr(G(M+"._labelText[0].text")),G(M+"._labelPos[0]"))
def info(n): S(n,w=1000); print(n,G(M+"._labelCount"),G("camera Transform.position"),G("camera Transform.eulerAngles"),flush=True)
key(SC["v"]); time.sleep(1); info("L1")
key(SC["s"],1.2); time.sleep(.6); info("L2")
key(SC["s"],1.2); time.sleep(.6); info("L3")
