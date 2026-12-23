"""an attempt finished with the site away: its file is copied, then sent"""
from up import *
p=start("u2"); mode("drop"); finish("u2"); time.sleep(1); o=[f for f in ls() if f.endswith(".attempt") and "refused" not in f and "open" not in f]
os.makedirs(r"..\held",exist_ok=True); [shutil.copy(os.path.join(AT,f),r"..\held") for f in o]; mode(""); print("sent:",waitlog(p,"log sent",60)); show(p); ls()
