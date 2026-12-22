"""savehash.py <out file>: read only - every save file with size, dates and hash. Run it from the Claude app and from a terminal outside it."""
import os,sys,hashlib,datetime as D
R=os.path.expanduser(r"~\AppData\LocalLow\SKS\TheForest"); t=lambda s:D.datetime.fromtimestamp(s,D.timezone.utc).isoformat()[:19]; n=0
with open(sys.argv[1],"w",encoding="utf-8") as o:
    for d,_,fs in sorted(os.walk(R)):
        for f in sorted(fs):
            p=os.path.join(d,f); s=os.stat(p); n+=1
            o.write("|".join([p[len(R):],str(s.st_size),t(s.st_mtime),t(s.st_ctime),hashlib.sha256(open(p,"rb").read()).hexdigest().upper()])+"\n")
print(n,"files")
