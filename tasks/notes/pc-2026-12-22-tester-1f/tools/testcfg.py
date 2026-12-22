"""Puts the test config in place: sends off, site address dead, bridge on. The author's own is in backup/."""
import re,sys
p=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\com.deter.forestoverlay.cfg"
b=open(p,"rb").read().decode("utf-8")
def s(sec,k,v):
    global b
    i=b.index("[%s]"%sec); j=b.find("\n[",i+1); j=len(b) if j<0 else j
    blk=b[i:j]; n,c=re.subn(r"(?m)^%s = [^\r\n]*"%re.escape(k),lambda m:"%s = %s"%(k,v),blk); assert c==1,(sec,k,c)
    b=b[:i]+n+b[j:]
url=sys.argv[1] if len(sys.argv)>1 else "http://127.0.0.1:9"
for k in "SendRuns SendProblems SendPerformance SendRunAttempts SpeedrunSend".split(): s("Site",k,"false")
s("Site","Url",url); s("Diagnostics","TestBridge","true")
open(p,"wb").write(b.encode("utf-8")); print("ok")
