import sys,os,importlib.util
R=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\cool-golick-acf042"; os.chdir(R); sys.path[:0]=[R+r"\scripts","C:/ForestCopies/t2-530"]
import guard
sp=importlib.util.spec_from_file_location("playround",R+r"\scripts\play-round.py"); M=importlib.util.module_from_spec(sp); sp.loader.exec_module(M)
assert M.e2e.load_slot is guard.load_slot
sys.exit(M.main(sys.argv[1:]))
