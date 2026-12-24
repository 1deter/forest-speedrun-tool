import sys; from zl import *
RD=os.path.join(os.path.dirname(q.DIR),"runs","zz7"); import glob; d=glob.glob(RD+"/*_24.968.run*")[0].replace("\\","/")
R(["tp -48 95 -693 270","wait 6"]); print("watcher",P())
for n,v in(("off","false"),("on","true")):
    z("call static:Zt1 Arm "+v,'call static:Zs1 Watch "%s"'%d if " " in d else "call static:Zs1 Watch "+d,"wait 2"); seek(3); play(); time.sleep(4); play(True); R(["wait .3","shot ot_"+n])
    c=[float(v) for v in re.findall(r"-?[\d.]+",G("camera Transform.position"))][:3]
    print(n,on(),G(M+"._clock.T"),c,re.findall(r'returned "(.*?)"',z("call static:Zt1 Looks %s/../z10/ot_%s.txt %s %s 80"%(O,n,c[0],c[2]),show=False))); esc(); time.sleep(1.5)
