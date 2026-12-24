import sys; MO=sys.argv[1]; sys.argv[1]="none"
from hold import *
F="call static:Fp1 "; FD="C:/ForestCopies/t60/burn"; os.makedirs(FD,exist_ok=True)
def fdll(): dll(); R_("call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t60/probe/out/Fp1.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null")
def ff(*l,**k):
    r=R_(*[F+q if q[0].isupper() else q for q in l],**k)
    for b in r:
        if b.cmd.startswith(F) and b.lines: print(b.cmd[len(F):][:28],"|",said(b)[:2600].replace("\n"," / "))
    return r
if MO=="try":
    fdll(); R_("set static:Cheats NoEnemies false","tp 650 95.1 -700 0","wait .5"); ff("Enemy x amount_bogus=1 650 -688"); ff("Enemy a amount_male=1 650 -688","wait 1.5","Hp a 100000","Animal r rabbitGo 647 -692","Animal l lizardGo 653 -692","wait .3","Burn a","wait .5","St a","Parts a","Flames","shot try","Burn r","wait .3","St r"); shots(lib.Path(FD),["try"])
if MO=="b1":
    ff("Hp a 100000","Place a 650 -690","wait .3","Burn a","wait .6","St a","Parts a","Flames","wait 2","Kill a","wait .3","Flames","wait 2","Flames","wait 3","Flames","wait 6","Flames","wait 5","Flames")
