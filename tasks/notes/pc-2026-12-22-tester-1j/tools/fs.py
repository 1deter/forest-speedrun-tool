import re,sys
p=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\com.deter.forestoverlay.cfg"
b=open(p,"rb").read().decode("utf-8")
for a in sys.argv[1:]:
    k,v=a.split("=",1); b,n=re.subn(r"(?m)^%s = [^\r\n]*"%re.escape(k),lambda m:"%s = %s"%(k,v),b); print(k,n)
open(p,"wb").write(b.encode("utf-8"))
