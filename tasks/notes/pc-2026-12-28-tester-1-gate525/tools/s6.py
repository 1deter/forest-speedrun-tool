# step 3: captures and loads in several orders
exec(open("C:/ForestCopies/t93/s.py").read())
p,S=json.load(open("C:/ForestCopies/t93/out/at.json")); p=tuple(p); S=tuple(S); bad=[]; pics=[]; M=mark(); A,T="e2e-t93-A1",sys.argv[1]
B_,D_="e2e-t93-B"+T,"e2e-t93-D"+T
def see(tag,want,m0):
    n=tell(tag,p,S,m0); ok=n==want; print("   ->","ok" if ok else "WRONG, wanted %d"%want,flush=True)
    if not ok: bad.append(tag)
    aim(p,S); k="S%02d"%len(pics); shot(k); pics.append(k)
def load(x,want,tag): m0=mark(); r=run("restore "+x,"wait 1.5")[0]; see("load "+tag+(" ERR %s"%r.error if r.error else ""),want,m0)
def take(tag): m0=mark(); aim(p,S); key(); see(tag,0,m0)
load(A,1,"A"); take("E")
r=run("capture "+B_,"wait 1")[0]; print("capture B",r.error)
load(A,1,"A"); load(B_,0,"B"); load(B_,0,"B again"); load(A,1,"A")
take("E by hand"); load(B_,0,"B after hand"); load(A,1,"A")
aim(p,S); r=run("capture "+D_,"wait 1")[0]; print("capture D",r.error)
load(B_,0,"B"); load(D_,1,"D"); load(A,1,"A last")
print("WRONG:",bad or "none"); print("stay away / errors:",said(M,"stay away, not in","put back that read","xception","[Error") or "none"); sheet(*pics)
