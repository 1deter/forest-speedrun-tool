from gcur import *
import shutil
INV=LP+" Inventory."; D=os.path.dirname(q.DIR); FS=D+r"\savestates\segments\zzfr.fosave"
IDS=[29,78,80,48,56,57,53,37,38,175,207,83,143]
def views(): 
    t=R(["call %sInventoryItemViewsCache.get_Item 29"%INV]); v=re.findall(r"(#-?\d+) 'CraftedBomb",t); return v
def snap():
    t=R(["call %sAmountOf %d false"%(INV,i) for i in IDS]); am=re.findall(r"returned (?:Int32 )?(?:= )?(\d+)",t)
    b=re.findall(r"ActiveBonus = (\w+)",R(["get %s InventoryItemView.ActiveBonus"%v for v in views()] or ["wait 0"]))
    return dict(amount=dict(zip(IDS,am)) if len(am)==len(IDS) else t[-300:],logs=G(INV+"Logs.Amount"),held=sorted(re.findall(r"\] (\d+)",R([q.HELD]))),bonus=b,pos=P(),hp=G(LP+" Stats.Health")[:5])
def diff(a,b): return {k:(a[k],b[k]) for k in a if k not in("pos","hp") and a[k]!=b[k]}
if __name__=="__main__":
    shutil.copy(D+r"\savestates\segments\zzfl.fosave",FS); shutil.copy(D+r"\savestates\segments\zzfl.fosave",D+r"\savestates\zzq.fosave")
    t=open(D+r"\segments\zz-fl.txt").read().replace("zzfl","zzfr").replace("restore  = load\n",""); open(D+r"\segments\zz-fr.txt","w").write(t)
    R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload"])
    rec2("zzfr",[],[(1,"walk",K("11",.8)),(2.5,"stash",B("call %sStashEquipedWeapon false"%INV)),(3.5,"spear",B("call %sEquip 56 false"%INV)),(6,"end",lambda:None)],"fr")
    R(["restart zzfr","wait 2"]); print("start",snap())
