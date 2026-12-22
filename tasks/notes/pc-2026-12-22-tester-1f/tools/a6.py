from h import *
C=(140,360,980,1200)
for lab,c in (("Draw distance",(460,518)),("Go to",(280,304))):
  for hold in (.03,.1):
    R(["tab close","tab views","wait .3"]); cl(*c); typ("5"); S("e-"+lab[:2],C); key(ESC,hold); print(lab,hold,"open after ESC",OPEN())
R(["tab close"])
