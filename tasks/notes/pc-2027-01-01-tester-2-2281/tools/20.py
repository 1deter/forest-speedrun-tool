AT=(545.0,55.0,-13.0); S2="e2e-t2281-sleep"
for h,n,p in enemies(60):   # the awake ones of the camp that came by, sent off
    if quick([(h,n,p)])[0][1]!="sleeping": show("awake near",n,p)
def prep(r): return ["tp 545 55 -13 270"]
C5.make_state(r,S2,AT,prepare=prep,narrow=True); show("file",filed(S2)); pic("s-sleep-captured")
if filed(S2):
  for z in range(3): upset(); surf("s-sleep%d"%(z+1),S2,AT,secs=1)
