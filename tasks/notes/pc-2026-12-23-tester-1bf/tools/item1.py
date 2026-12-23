from h import *
L="static:TheForest.Utils.LocalPlayer "; I_="call "+L+"Inventory."
def rd():
    t=R([I_+"AmountOf 57 false",q.HELD]); a=re.search(r"AmountOf.*?returned (\d+)|AmountOf\(.*?= (\d+)",t); return re.findall(r"AmountOf\([^\n]*",t)[-1:],re.findall(r"\] (\d+)",t)
def step(l,cmds=(),fn=None,w=1.2):
    p=os.path.getsize(q.LOG)
    if cmds: R(list(cmds))
    if fn: fn()
    time.sleep(w); print("%-26s"%l,rd(),[x for x in log(p,"zzst|plit") if "Site" not in x][-4:])
if __name__=="__main__":
    R([I_+"AddItem 57 3 true false null","wait 1"]); 
    step("restart",["restart zzst","wait 1"]); step("W",fn=lambda:key("11",.05))
    step("equip stick",[I_+"Equip 57 false"]); S("s1",w=900)
    step("swap to axe",[I_+"Equip 80 false"]); step("back to stick",[I_+"Equip 57 false"])
    step("put away",[I_+"StashEquipedWeapon false"]); step("equip again",[I_+"Equip 57 false"]); S("s2",w=900)
    step("put away 2",[I_+"StashEquipedWeapon false"])
    move(30,0,14); time.sleep(.5); S("s3",w=900); print(R(["get camera Transform.eulerAngles"])[-120:])
