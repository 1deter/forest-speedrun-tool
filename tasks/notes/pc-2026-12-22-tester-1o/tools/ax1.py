from ax import *
RES(1920,1080); ns=[]
def sh(n): S(n,w=960,wait=.05); ns.append(n)
rec("zzt119w",10); ns.append("rec")
R(["restart zzt119w","wait 2"]); spear(); live("before WATCH"); sh("ax-b"); p=start("zzt119w",207,.3); sh("ax-w0"); time.sleep(3); sh("ax-w1"); live("in the replay",1)
key("13"); time.sleep(.8); S("ax-r",w=960); ns.append("ax-r"); key(ESC); live("after ESC"); sh("ax-e"); print("\n".join(x[:260] for x in log(p,"Replay|xception|hands")))
subprocess.run([sys.executable,"sh.py","ax_all","3","600"]+ns)
