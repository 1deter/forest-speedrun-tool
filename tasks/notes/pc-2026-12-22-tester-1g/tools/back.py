"""back.py [do]: files that differ from the starting copy; with do, puts the copy back"""
import os,sys,shutil,filecmp
A=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx"; B=r"C:\Users\user\AppData\Local\Temp\claude\s\916602243327\scratchpad\bak"
def ls(r): return {os.path.relpath(os.path.join(d,f),r) for d,_,fs in os.walk(r) for f in fs}
parts=sys.argv[2:] or ["config","plugins"]
for p in parts:
    a,b=os.path.join(A,p),os.path.join(B,p); fa,fb=ls(a),ls(b)
    new=sorted(fa-fb); gone=sorted(fb-fa); ch=sorted(f for f in fa&fb if not filecmp.cmp(os.path.join(a,f),os.path.join(b,f),False))
    print(p,"new",len(new),new[:60],"\n gone",gone,"\n changed",ch)
    if sys.argv[1:2]==["do"]:
        for f in new: os.remove(os.path.join(a,f))
        for f in gone+ch: os.makedirs(os.path.dirname(os.path.join(a,f)),exist_ok=True); shutil.copy2(os.path.join(b,f),os.path.join(a,f))
        for d,ds,fs in os.walk(a,topdown=False):
            r=os.path.relpath(d,a)
            if not os.listdir(d) and not os.path.isdir(os.path.join(b,r)): os.rmdir(d)
