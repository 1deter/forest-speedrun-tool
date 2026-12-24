import sys; W=sys.argv[1]; sys.argv=["x"]
from ob import *
R("tab close","tp 664 95.1 -693.5 60","wait 3","shot %sA"%W,"tp 654.5 95.1 -695 127","wait 3","shot %sB"%W); sheet([W+"A",W+"B"],2,W+".jpg")
