from h import *
cl(1186,173); time.sleep(.3); S("u0",w=640); key(ENT); time.sleep(.4)
cl(100,271 if 0 else 300); time.sleep(.3); cl(1180,800); time.sleep(.25); S("u1",w=640,wait=.02); time.sleep(3); S("u2",w=640); print(OPEN())
R(["tab close"])
print(re.findall(r"s-[0-9a-f]{12}",R(["newspot zzt2"]))); 
dn(SC["w"]); time.sleep(2.2); up(SC["w"]); time.sleep(.5); print(P()); print(R(["setend"])[-150:])
for i in range(2):
    key(SC["r"],.6); time.sleep(3.5); print(P()); dn(SC["w"]); time.sleep(3); up(SC["w"]); time.sleep(.6); S("u%d"%(3+i),w=640); print(P())
