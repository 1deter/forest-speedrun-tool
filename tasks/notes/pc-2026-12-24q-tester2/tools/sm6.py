from sm import *
W=[a for a in A0 if a!="x"][0]; X,Z=635,-681
def pl(): return left(X,Z)
R("restart zzs","waitidle 30","wait 1","tab close",timeout=60); cmpbest(); 
if W=="quick": R("capture zzqk","waitidle 30","wait .5",timeout=60)
time.sleep(5); snap(W+"_pre"); plants(W+"_pre"); m=mark(); print("far before",pl()); p0=pos()
R("call %s %s._timer.Run.Abort"%(P,M),"call %s %s.ToggleReplayCamera"%(P,M)); time.sleep(1.5)
if not on(): print("no cam"); since(m,"Replay camera|refus"); sys.exit()
seek(4.2); play(True); time.sleep(.5); seek(3.2); play()
_e=time.time()+9
while T()<3.95 and time.time()<_e: time.sleep(.02)
play(True); R("shot %s_bar"%W); print("bar T",T()); seek(20); play(); 
while T()<24 and on(): time.sleep(.1)
print("far in it",pl(),T()); R("shot %s_in"%W); m=mark()
if W=="rest": R("restart zzs","waitidle 30",timeout=60)
else: print([ (q.lines,q.error) for q in R("restore zzqk","waitidle 30",timeout=60)])
print("cam",on(),pos()); t0=time.time(); R("shot %s_out"%W); go(p0[0]-12,p0[2]+4,4); o=[]
while time.time()-t0<9: o.append((round(time.time()-t0,1),pl())); time.sleep(.6)
print(o); since(m,"far views|xception|asked again|\\[Error"); shot(W+"_bar",W+"_in",W+"_out"); json.dump([m,p0],open(O+"/%s.m"%W,"w"))
