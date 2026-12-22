"""flt.py <file> [main types,..]: a short view of pb.py's dump"""
import sys,re
ty=sys.argv[2].split(",") if len(sys.argv)>2 else []
for l in open("../out/"+sys.argv[1],encoding="utf-8"):
    l=l.rstrip()
    if l.startswith("F "):
        m=re.match(r"F (\w+)\.(.*?) = (.*)",l)
        if not m or m[1] not in ty or m[3] in("False","0","null","(0.00, 0.00, 0.00)",""): continue
        print("  "+m[1][:4]+"."+m[2]+"="+m[3][:110],end=";"); continue
    if l.startswith(("MB ","COL ")) and ("PickUp" in l or "Billboard" in l): continue
    print("\n"+l[:330],end="")
print()
