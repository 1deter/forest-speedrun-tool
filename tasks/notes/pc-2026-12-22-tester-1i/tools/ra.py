from h import *
p=os.path.getsize(q.LOG); key(ENT)
for i in range(45):
    time.sleep(1)
    if log(p,"attempt \d+ started"): break
print(i,"\n".join(log(p,"attempt|Run mode")[:6])); time.sleep(1)
R(["tab runs","wait .8"]); S("ra0",w=1024); key(ENT); time.sleep(1.2); S("ra1",w=1024); print("open",OPEN(),"\n".join(log(p,"attempt")[-3:]))
