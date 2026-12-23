"""new runner: register fails at the start, both sends at the finish"""
from up import *
pick(); mode("drop"); p=start("u1"); print("no register:",waitlog(p,"ould not register|not registered|no start code",40)); mode(""); finish("u1"); print("sent:",waitlog(p,"log sent",45)); time.sleep(3); show(p); ls()
