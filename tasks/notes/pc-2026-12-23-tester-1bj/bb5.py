from bb0 import *
tr=objs("trapTrigger",60)[0][0]
print(R(["get %s trapTrigger.sprung"%tr,"get %s trapTrigger.resetTrigger"%tr,"get %s trapTrigger.resetTrigger.activeInHierarchy"%tr,"get %s trapTrigger.resetTrigger.transform.position"%tr])[-520:])
pp=re.search(r"resetTrigger.transform.position = \((.*?)\)",R(["get %s trapTrigger.resetTrigger.transform.position"%tr])).group(1).split(","); x,y,z=map(float,pp)
R(["tp %.2f %.2f %.2f 0"%(x,95.3,z-2.6),"wait 1.2"]); move(6,0,40); time.sleep(.4); S("g0",w=900); print([ (a,objs(a,6)) for a in ("ResetTraps","resetTraps","ItemCost","trapReset")])
