from pr import *
v=sys.argv[1]; eye=lambda n:z("call static:Zs1 Eye %s/../z10/%s.png -826.5 112 878 24 21"%(O,n),show=False)
print(subprocess.run([sys.executable,"ld0.py"],capture_output=True,text=True).stdout.strip().split("\n")[-1]); R(RM)
z("call static:Zt1 Arm "+v,"call static:Zu1 Arm "+v,show=False); R(["go zzp","wait 3","select zzp"]); watch(); play()
for s in (5,9):
    while float(G(M+"._clock.T"))<s: time.sleep(.1)
    eye("eye_%s%d"%(v,s))
esc(); time.sleep(.5); eye("eye_%s_esc"%v); print("done",on())
