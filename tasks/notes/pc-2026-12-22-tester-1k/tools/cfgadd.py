"""cfgadd.py Section Key=value ...: sets a key, adding the line when it is missing"""
import sys,re
p=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\com.deter.forestoverlay.cfg"
b=open(p,"rb").read().decode("utf-8"); nl="\r\n" if "\r\n" in b else "\n"; sec=sys.argv[1]
for a in sys.argv[2:]:
    k,v=a.split("=",1); i=b.index("[%s]"%sec); j=b.find("\n[",i+1); j=len(b) if j<0 else j; blk=b[i:j]
    n,c=re.subn(r"(?m)^%s = [^\r\n]*"%re.escape(k),lambda m:"%s = %s"%(k,v),blk)
    if not c: h="[%s]"%sec; n=blk.replace(h,h+nl+nl+"%s = %s"%(k,v),1)
    b=b[:i]+n+b[j:]; print(sec,k,"set" if c else "added")
open(p,"wb").write(b.encode("utf-8"))
