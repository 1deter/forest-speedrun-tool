"""run A, item 5: d singed and lives, b doused+killed, c lit again 5 s later+killed, v creepy"""
import sys; sys.argv=["fa","x"]
import fa; from fa import *; import json,shutil
OU="C:/ForestCopies/t70/out"; fa.ID="e2e-burnF"; S=[]; EV=[]
def ev(n,v): EV.append([n,float(q("Clock").split()[-1])]); print(n,EV[-1][1],str(v)[:110],flush=True)
def sn(n): v=q("Clock"); R_("shot fa_"+n); S.append([n,float(v.split()[-1])])
def main():
    e2e.to_title(t); e2e.load_slot(t,5); fdll(); cheats(); L=Tail(); m=begin(fa.ID); q("Rec %s/fa_run.txt 0.1"%OU)
    spawn("d","amount_male",645,-684,100000); face("d"); ev("d lit",q("Burn d")); time.sleep(1); sn("d1")
    spawn("b","amount_male",650,-682,100000); face("b"); ev("b doused",q("Douse b")); ev("b lit",q("Burn b")); time.sleep(1.5); sn("b1"); q("Hp b 1"); ev("b kill",q("Kill b")); time.sleep(.8); sn("b2")
    spawn("c","amount_male",655,-684,100000); face("c"); ev("c lit",q("Burn c")); tc=time.time()
    while time.time()-tc<5: time.sleep(.05)
    ev("c doused",q("Douse c")); ev("c lit2",q("Burn c")); time.sleep(1); sn("c1"); q("Hp c 1"); ev("c kill",q("Kill c")); time.sleep(1); sn("c2")
    spawn("v","amount_armsy",650,-680,100000); face("v"); ev("v doused",q("Douse v")); ev("v lit",q("Burn v")); time.sleep(1.5); sn("v1"); q("Hp v 1"); ev("v kill",q("Kill v")); time.sleep(3); sn("v2")
    last=time.time()
    for _ in range(60):
        n=sum(int(l.split("|")[5])>0 for l in q("Flames").splitlines() if l.count("|")>5)
        if n: last=time.time()
        if time.time()-last>1.5: break
        time.sleep(.5)
    ev("all out",""); R_(F+"Stop"); finish(m); json.dump([S,EV],open(OU+"/fa.json","w")); shots(OUT,["fa_"+k for k,_ in S])
    for k,_ in S: shutil.move(str(OUT/("fa_%s.png"%k)),OU+"/fa_%s.png"%k)
    logs2(L)
main()
