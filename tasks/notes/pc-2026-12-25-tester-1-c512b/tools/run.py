"""run.py <tag> [clicks...]: Enter = PLAY, filmed at the top centre until 9 s after ATTEMPT N STARTED"""
from st import *
T=sys.argv[1]; go(T+"0",sys.argv[2:]); p=os.path.getsize(q.LOG); key(os.environ.get("K","1C"),float(os.environ.get("H",".05")))
O=film(T,70,r"attempt \d+ started",after=9); strip(O,T+"film"); grab(T+"end",1300); print("\n".join(log(p,"Run mode|xception")[-8:]))
