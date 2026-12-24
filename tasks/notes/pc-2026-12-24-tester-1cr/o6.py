from o5 import *
st("A",A,shot=False); R([A,"wait 1.5"]); 
C2=(0,0,2560,1440)
S("x0",None,1300); print(R(["get static:UnityEngine.Screen width","get static:UnityEngine.Screen height"])[-200:])
k=2560/1300.
# contrast back to its end
front(); I.point_at(int(395*k),int(506*k)); time.sleep(.1); I.mouse(0,0,0,2); time.sleep(.1)
for x in range(395,520,12): I.point_at(int(x*k),int(506*k)); time.sleep(.02)
I.mouse(0,0,0,4); time.sleep(.2); S("x1",None,1300)
click(448*k,89*k); time.sleep(.5); pt(900*k,650*k); S("x2",None,1300)
click(627*k,89*k); time.sleep(.5); pt(900*k,650*k); S("x3",None,1300)
grid(["x0","x1","x2","x3"],"X",2,900)
