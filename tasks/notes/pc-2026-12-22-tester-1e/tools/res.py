from h import *
w,hh,f=sys.argv[1:4]
R(["call static:UnityEngine.Screen SetResolution %s %s %s"%(w,hh,f),"wait 2"])
print([G("static:UnityEngine.Screen "+k) for k in("width","height","fullScreen")])
