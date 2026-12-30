"""show.py: the real showcase, only that the slot list is looked at before a load"""
import sys,importlib.util,os
S=os.path.dirname(os.path.abspath(__file__)); R=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\modest-mayer-cdf437"
os.chdir(R); sys.path.insert(0,S); os.makedirs(S+"/box",exist_ok=True)
sp=importlib.util.spec_from_file_location("showmain",R+r"\scripts\replay-showcase.py"); M=importlib.util.module_from_spec(sp); sp.loader.exec_module(M)
import guard
sys.exit(M.main(["--by","tester-1","--main","--slot","1","--no-deploy","--wait","60"]+sys.argv[1:]))
