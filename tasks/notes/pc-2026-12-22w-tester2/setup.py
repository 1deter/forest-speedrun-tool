"""setup.py on|off: my spots, start states and RecordActors in / out of the copy (game closed)"""
import sys,shutil,glob,os
K=r"C:\ForestCopies\t20\keep"; C=r"C:\ForestCopies\2\BepInEx\config"; F=C+r"\ForestOverlay"; on=sys.argv[1]=="on"
c=C+r"\com.deter.forestoverlay.cfg"; d=open(c,"rb").read(); a,z=(b"false",b"true") if on else (b"true",b"false")
n=d.replace(b"RecordActors = "+a,b"RecordActors = "+z); open(c,"wb").write(n); print("RecordActors",on,n!=d)
S=F+r"\segments\my-segments.txt"
if on and not os.path.exists(K+r"\my-segments.t20-before.txt") and os.path.exists(S): shutil.copy(S,K+r"\my-segments.t20-before.txt")
shutil.copy(K+(r"\my-segments.t19.txt" if on else r"\my-segments.t20-before.txt"),S)
for f in glob.glob(K+r"\s-1*.fosave"):
    t=F+r"\savestates\segments"+"\\"+os.path.basename(f)
    if on: shutil.copy(f,t)
    elif os.path.exists(t): os.remove(t)
print(os.listdir(F+r"\savestates\segments"))
