from lab import *
def files(sid):
    d=str(e2e.CONFIG/'runs'/sid); return sorted(os.listdir(d)) if os.path.isdir(d) else []
