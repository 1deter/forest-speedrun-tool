"""pk1.py <spot,..> <pause s>: loads each spot (its Loaded line), then the pause menu for a while; the files before / after, each packed one unpacked and compared"""
import b,key,click,sys,time,glob,os,re,subprocess,shutil,quick
R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"; LOG=quick.LOG; h,_=click.window()
S=sys.argv[1].split(","); secs=float(sys.argv[2]); keep=r"C:\ForestCopies\t34\keep\was"; os.makedirs(keep,exist_ok=True)
def ls(): return sorted(glob.glob(R+r"\s-*\*.run*"))
def cnt(l): return "%d text, %d packed"%(sum(x.endswith(".run") for x in l),sum(x.endswith(".fpk") for x in l))
pos=os.path.getsize(LOG); a=ls(); print("before",cnt(a))
for f in a:
    if f.endswith(".run"): shutil.copy(f,os.path.join(keep,os.path.basename(f)))
mt={os.path.basename(f)[:-4] if f.endswith(".fpk") else os.path.basename(f):os.path.getmtime(f) for f in a}
b.run("\n".join(["set static:Cheats GodMode true"]+sum([["select "+s,"restart "+s,"waitidle 20","wait .6"] for s in S],[])),60)
key.key(h,0x1b); 
r=b.run("wait .8\nget static:UnityEngine.Time timeScale\nshot pk0\nwait .3",20); print(r[1][1][:1])
t0=time.time(); last=None
while time.time()-t0<secs:
    c=cnt(ls())
    if c!=last: print("  %.1f s: %s"%(time.time()-t0,c)); last=c
    time.sleep(.25)
key.key(h,0x1b); r=b.run("wait .5\nget static:UnityEngine.Time timeScale\nshot pk1\nwait .2",20); print(r[1][1][:1])
z=ls(); print("after",cnt(z)); ok=bad=moved=0; A=B=0
import tempfile
t=tempfile.mkdtemp(dir=r"C:\ForestCopies\t34\out"); L=[]
for f in z:
    n=os.path.basename(f)
    if f.endswith(".fpk") and os.path.exists(os.path.join(keep,n[:-4])): shutil.copy(f,t); L.append(n)
    k=n[:-4] if f.endswith(".fpk") else n
    if k in mt and abs(mt[k]-os.path.getmtime(f))>2: moved+=1
if L: subprocess.run([r"C:\ForestCopies\t34\unpack\RunUnpack.exe"]+[os.path.join(t,n) for n in L],capture_output=True)
for n in L:
    x=open(os.path.join(keep,n[:-4]),"rb").read(); y=open(os.path.join(t,n[:-4]),"rb").read(); A+=len(x); B+=os.path.getsize(os.path.join(t,n))
    if x==y: ok+=1
    else: bad+=1; print("DIFF",n,len(x),len(y))
print("byte-equal",ok,"different",bad,"| text KB",A>>10,"packed KB",B>>10,"| file time changed",moved)
for l in open(LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"Loaded \d+ att|pack|xception|\[Error|Could not",l): print("LOG",l[:230])
