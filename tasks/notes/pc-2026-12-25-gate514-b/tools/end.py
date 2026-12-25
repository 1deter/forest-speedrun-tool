from lab import *
run('call static:UnityEngine.Screen SetResolution 2560 1664 false','wait 2','get static:UnityEngine.Screen width','get static:UnityEngine.Screen height')
print(g.call('game',{'action':'close'})[:160])
