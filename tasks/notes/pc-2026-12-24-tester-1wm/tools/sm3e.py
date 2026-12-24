from sm3 import *
if on(): esc()
p0=os.path.getsize(q.LOG); KS=sys.argv[1:]; B=(560,240,1360,840); c=lambda n:S("q"+n,B,800,.35); rows=[]
for i,k in enumerate(KS): Z("call static:An6 Put %s %s -699"%(k,648+2*i))
R(["call %s.ToggleReplayCamera"%PM,"wait .6"])
for k in KS:
    Z("call static:Bl1 Clear"); free(650,94.4,-697.6,8,0); seek(4,"false"); print(Z("call static:An8 Pin %s 1.9 0 -.3 false 0"%k)[:80])
    R(["call static:Bl1 Make %s %s %s -693.8"%(r,x,94.0+h) for r,x,h in(("AfterPlantBurnSmoke",650.6,-.6),("AfterPlantBurnSmoke",649.4,-.6),("BloodHitLeftRight",649.4,.1),("BloodHitBluntObj",650.6,.1),("BloodHitStick",650,.1))]+["wait 1.1","set %s.Paused true"%CK,"wait .3"])
    c(k+"H"); R(["call %s Back"%RA]); c(k+"S"); R(["call %s Hide null"%RA]); c(k+"H2"); Z("call static:An8 Un")
o=Image.new("RGB",(1500,375*len(KS)))
for i,k in enumerate(KS):
    for j,n in enumerate(("H","S","H2")): o.paste(Image.open(SH+"/q%s%s.jpg"%(k,n)).resize((500,375)),(j*500,i*375))
o.save(N+"/t2/shots/q.jpg",quality=88); print([l[:160] for l in log(p0,"xception")][:4])
