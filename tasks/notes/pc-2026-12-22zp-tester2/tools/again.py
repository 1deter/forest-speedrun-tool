"""again.py: three runs left by a restart after 21, 23, 25 s, then one finished at 24 s; the log's lines and the file"""
import b,re,os,glob,quick
S="s-16a000000001"; R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"+"\\"+S; old=set(glob.glob(R+r"\*")); pos=os.path.getsize(quick.LOG)
L=["restart "+S,"waitidle 20","wait 1"]
for s in (21,23,25): L+=["tp 655 95.3 -688 90","wait %d"%s,"restart "+S,"waitidle 20","wait 1"]
L+=["tp 655 95.3 -688 90","wait 24","tp 650 97 -620 180","wait .4"]
for c,r in b.run("\n".join(L),130):
    if "rror" in " ".join(r): print(c,r)
print([(os.path.basename(f),os.path.getsize(f)) for f in set(glob.glob(R+r"\*"))-old])
b.run("shot g0\nwait 4")
for l in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"xception|\[Error|\[Warn|Upload|finished in|unfinished|pack",l) and "Bridge #" not in l: print("LOG",l[:200])
