from en0 import *
import en0
snap0=en0.snap
def snap():
    d=snap0(); d["max"]=[G2(i) for i in (57,53)]; return d
def G2(i): return re.search(r"returned (\d+)",R(["call %sGetMaxAmountOf %d"%(INV,i)])).group(1)
BON="BurningAmmo"
def own():
    R(["restart zzfr","wait 1.5"]); key("11",.25); R(["tp 662 95.6 -680 0","wait .4","call %sStashEquipedWeapon false"%INV,"wait .3","call %sStashLeftHand"%INV,"wait .5","call %sRemoveItem 57 7 true true"%INV,"call %sRemoveItem 53 3 true true"%INV]+["set %s InventoryItemView.ActiveBonus %s"%(v,BON) for v in views()]+["call %sSetMaxAmountBonus 57 15"%INV,"call %sSetMaxAmountBonus 53 5"%INV,"call %sEquip 56 false"%INV,"wait 1.2"])
    R(["call BepInEx_Manager OverlayPlugin._host._modules[runtimer].AbortRun","wait .3"]); return snap()
def watch():
    p=os.path.getsize(q.LOG); R(["call %s.ToggleReplayCamera"%PR]); t0=time.time()
    while G(PR+"._camOn")!="True" and time.time()-t0<15: time.sleep(.15)
    time.sleep(.8); return p
def lg(p): return "\n".join("    "+x[:190] for x in log(p,"back failed|putting the|Replay camera: (off|the bag|the start|bag|your|stats)|[Bb]ag |[Ll]ogs|not captured|teleported|not restored|hands|xception"))
if __name__=="__main__":
    a=own(); print("own  ",a); S("e_own",w=640); p=watch(); print("on",G(PR+"._camOn"),"during",diff(a,snap())); S("e_on",w=640)
    if sys.argv[1]=="esc":
        key(ESC); t=R(["capture zzcap%d"%int(time.time()%1000),"wait 4"]); print("capture:",[l for l in t.splitlines() if "aptur" in l][:3])
    if sys.argv[1]=="go": R(["go zzb1","wait 4"])
    if sys.argv[1]=="restart": R(["restart zzfr","wait 4"])
    if sys.argv[1]=="quick": R(["restore zzq","wait 4"])
    if sys.argv[1]=="twice": key(ESC); time.sleep(4); print("1st",diff(a,snap())); watch(); print("2nd on",G(PR+"._camOn")); key(ESC); time.sleep(4)
    if sys.argv[1]=="fail":
        open(FS,"wb").write(b"junk"); R(["restart zzfr","wait 4"]); shutil.copy(D+r"\savestates\segments\zzfl.fosave",FS)
    b=snap(); print("after",sys.argv[1],"changed against own:",diff(a,b),"pos",a["pos"],b["pos"],"on",G(PR+"._camOn")); S("e_"+sys.argv[1],w=640); print(lg(p))
    subprocess.run([sys.executable,"sh.py","e_"+sys.argv[1]+"s","3","420","e_own","e_on","e_"+sys.argv[1]])
