from gcur import *
INV=LP+" Inventory."
def bl(): return [h for h,l in re.findall(r"^(#-?\d+)\s+(.*)",R(["type Light 14"]),re.M) if "Replica" in l and "Bomb" in l][0]
def r(h): 
    t=R(["get %s Light.range"%h]); return float(re.search(r"= (-?[\d.]+)",t).group(1))
def to(t): R(["call %s.Seek %.4f"%(CK,t-float(G(CK+".T"))),"wait .2"])
for tag,cmd in (("empty hands","%sStashEquipedWeapon false"%INV),("bomb in hand","%sEquip 29 false"%INV),("torch","%sEquip %s false"%(INV,sys.argv[1] if len(sys.argv)>1 else 29))):
    R(["call "+cmd,"wait .8"]); p=won("zzd2"); R(["set %s.Paused true"%CK,"call %s.SetView FirstPerson"%PR]); to(8.5); h=bl(); o=[]
    for t in (8.5,8.6,8.75,9.0,9.3,10.1): to(t); o.append((G(CK+".T"),r(h)))
    print(tag,o); to(8.2); R(["set %s.Paused false"%CK]); t=R(["get %s Light.range"%h,"wait .03"]*40); v=[float(x) for x in re.findall(r"range = (-?[\d.]+)",t)] or t[:300]; print("  playing",v)
    key(ESC); time.sleep(.7); print([x[:160] for x in log(p,"FlickerRed|Held lights|not found|xception")])
