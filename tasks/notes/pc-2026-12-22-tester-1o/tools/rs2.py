exec(open("cnt.py").read().split("cn(\"now")[0])
def ctl(gap): R(["restart zzt119w","wait 6","restart zzt119w","wait %s"%gap,"restart zzt119w","wait 4"]); cn("control, restart again after %s s"%gap)
def rep(h):
    R(["restart zzt119w","wait 6"]); p=start("zzt119w",207,h,False); key(F2); time.sleep(.35); ck(871,506); time.sleep(4); print(log(p,"camera: off")); cn("RESTART in a replay, hold %s"%h); print("   "+"\n   ".join(x[:420] for x in log(p,"families|nem(y|ies)|mutant|xception|actors:")))
for a in sys.argv[1:]:
    k,v=a.split(":"); (ctl if k=="c" else rep)(float(v))
