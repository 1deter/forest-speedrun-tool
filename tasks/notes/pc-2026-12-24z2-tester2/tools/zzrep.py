import sys,os; FF=sys.argv[1]; sys.argv=["x","b"]
from b23 import *
R=attach(FF); R.do("set %s %s.Paused true"%(P,R.c)); replay(R,"rep")
