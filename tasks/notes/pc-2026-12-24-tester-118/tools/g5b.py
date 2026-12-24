from g6 import *
p=os.path.getsize(q.LOG); box=None
seek(4.6,True); R(["wait .4"]); S("j46",w=900); seek(12,True); R(["wait .4"]); seek(3,True); R(["wait .6"]); S("j3",(700,150,1300,800),w=600); S("j3f",w=900)
def mesh(): return re.sub(r"\s+"," ",R(["type SheenBillboard 6"]).split("\n",1)[1])[:230]
seek(12,True); R(["wait .5"]); esc(); R(["wait .7"]); S("eESC",w=900); print("ESC",on(),mesh())
R(["restart "+SP,"wait 1"]); print(R(["capture zzcap5"])[-60:])
def go12(): wopen(); seek(12,True); R(["wait .5"])
go12(); R(["restart "+SP,"wait 1"]); S("eRES",w=900); print("RESTART",on(),mesh())
go12(); R(["restore zzcap5","wait 1"]); S("eQL",w=900); print("QL",on(),mesh())
wopen(); seek(45.5,False); 
for _ in range(20):
    time.sleep(.4)
    if not on() or G(CK+".Paused")=="True" or float(G(CK+".T"))>46.7: break
print("end: on",on(),"T",G(CK+".T")); S("eEND0",w=900)
if on(): esc()
R(["wait .7"]); S("eEND",w=900); print("END",on(),mesh())
sheet(["j46","j3f","eESC","eRES","eQL","eEND"],"g5e",3,520); show("food",st("z")); print("\n".join(l[:180] for l in log(p,"xception|Warning")[-6:]))
