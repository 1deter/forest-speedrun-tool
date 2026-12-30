import re,io,os
R="C:/ForestCopies/2/BepInEx/config/"
for f in os.listdir(R):
    if not f.endswith(".cfg"): continue
    sec=""
    for l in io.open(R+f,encoding="utf-8-sig"):
        l=l.strip()
        if l.startswith("["): sec=l
        elif "=" in l and not l.startswith("#"):
            k,v=[x.strip() for x in l.split("=",1)]
            if re.search(r"token|key$|apikey|secret|password",k,re.I) and not re.fullmatch(r"(F\d+|\w|None|Keypad\w+)?",v): v="set (hidden)"
            if re.search(r"RecordActors|TestBridge|Upload|Send|Report|Token|ApiKey|Asked|speedrun",sec+k,re.I): print(f,sec,k,"=",v if v else "empty")
