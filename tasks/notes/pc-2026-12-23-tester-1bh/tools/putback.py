"""putback.py: LogOutput.log, the game's registry values and the save slots against the copy made at the start; puts log and registry back"""
import subprocess,re,os,shutil,filecmp
S=os.path.abspath("../.."); K=r"HKCU\Software\SKS\TheForest"; e=dict(os.environ,MSYS_NO_PATHCONV="1")
def vals(f):
    t=open(f,encoding="utf-16").read(); t=t.replace("\\\n  ",""); return dict(re.findall(r'(?m)^"((?:[^"\\]|\\.)*)"=(.*)$',t))
def exp(n): f=os.path.join(S,n); subprocess.run(["reg","export",K,f,"/y"],capture_output=True); return vals(f)
a=vals(S+r"\bak\prefs.reg"); b=exp("now.reg"); print("registry changed",[k[:60] for k in a if b.get(k)!=a[k]],"new",[k for k in b if k not in a])
for k in b:
    if k not in a: subprocess.run(["reg","delete",K,"/v",k.replace('\\\\','\\'),"/f"],capture_output=True)
subprocess.run(["reg","import",S+r"\bak\prefs.reg"],capture_output=True); b=exp("now.reg"); print("registry equals the start copy:",a==b)
B=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx"; shutil.copy2(S+r"\bak\LogOutput.log",B+r"\LogOutput.log")
def ls(r): return {os.path.relpath(os.path.join(d,f),r) for d,_,fs in os.walk(r) for f in fs}
L=os.path.expanduser(r"~\AppData\LocalLow\SKS\TheForest\76561197966559397\SinglePlayer")
import glob; Rm=glob.glob(r"C:\Program Files (x86)\Steam\userdata\*\242760\remote")[0]
for n,x,y in [(s,os.path.join(L,s),S+"\\bak\\saves\\"+s) for s in ("Slot1","Slot2","Slot3","Slot4","Slot5")]+[("steam remote",Rm,S+r"\bak\remote")]:
    f,g=ls(x),ls(y); d=sorted(f^g)+[q for q in f&g if not filecmp.cmp(os.path.join(x,q),os.path.join(y,q),False)]; print(n,"same" if not d else d)
print("0\\SinglePlayer:",os.listdir(os.path.join(L,r"..\..\0\SinglePlayer")))
