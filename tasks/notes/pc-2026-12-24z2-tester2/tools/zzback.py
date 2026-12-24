import sys,os; FF=sys.argv[1]; sys.argv=["x","b"]
from b23 import *
R=attach(FF); watch(R); R.replay("back",-1); logs()
