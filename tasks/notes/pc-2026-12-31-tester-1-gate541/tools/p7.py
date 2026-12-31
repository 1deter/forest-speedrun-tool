exec(open("C:/ForestCopies/t144/tools/A.py").read())
g.run("call static:UnityEngine.Screen SetResolution 1366 768 false","wait 2")
clk(90,675); r.shot("sm1"); clk(90,675); r.shot("sm2"); clk(94,712,1.5); show("open after BACK at 1366x768",o.is_open(r),exact())
g.run("call static:UnityEngine.Screen SetResolution 1920 1080 false","wait 2")
