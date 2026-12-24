"""run A, item 5: d singed and lives, b doused+killed, c lit again 5 s later+killed, v creepy"""
import sys; sys.argv=["fa","x"]
import fa; from fa import *; import json,shutil
OU="C:/ForestCopies/t70/out"; fa.ID="e2e-burnG"; S=[]; EV=[]
def ev(n,v): EV.append([n,float(q("Clock").split()[-1])]); print(n,EV[-1][1],str(v)[:110],flush=True)
def sn(n): v=q("Clock"); R_("shot fa_"+n); S.append([n,float(v.split()[-1])])
def main():
    q("Clear"); L=Tail(); m=begin(fa.ID); q("Rec %s/fg_run.txt 0.1"%OU)
    spawn("c","amount_male",650,-683,100000); face("c"); ev("c lit",q("Burn c")); tc=time.time()
    while time.time()-tc<5: time.sleep(.05)
    ev("c doused",q("Douse c")); ev("c lit2",q("Burn c")); time.sleep(1); sn("c1"); q("Hp c 1"); ev("c kill",q("Kill c")); time.sleep(1); sn("c2")
    last=time.time()
    for _ in range(60):
        n=sum(int(l.split("|")[5])>0 for l in q("Flames").splitlines() if l.count("|")>5)
        if n: last=time.time()
        if time.time()-last>1.5: break
        time.sleep(.5)
    ev("all out",""); R_(F+"Stop"); finish(m); json.dump([S,EV],open(OU+"/fg.json","w")); shots(OUT,["fa_"+k for k,_ in S])
    for k,_ in S: shutil.move(str(OUT/("fa_%s.png"%k)),OU+"/fa_%s.png"%k)
    logs2(L)
main()
