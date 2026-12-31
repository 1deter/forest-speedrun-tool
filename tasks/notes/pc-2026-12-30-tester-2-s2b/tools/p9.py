def males(m=60): return [(h,p) for h,p in s.nearest(r,"EnemyHealth",m)]
for i in range(5):
    f35.call(r,"male" if i%2==0 else "female",6); g.run("wait 1.5")
    if males(): break
show("tries",i+1,males())
if males():
    f35.angry(r)
    h,p=males()[0]
    pic("live")
    q=n9.here(r)
    c.make_state(r,"e2e-r9-limb",(f.X,y,f.Z),hands=True,start="manual")
    show("after capture",males()); 
    b("type EnemyHealth 60 max=8","type DamageCorpse 60 max=10")
g.run("tp 443 86 7.75","wait 4"); 
b("type CutPlant 40 max=6","type CutBush2 40 max=8","type BushDamage 40 max=6","get #1030260 GreebleZone.instances"); pic("zone")
