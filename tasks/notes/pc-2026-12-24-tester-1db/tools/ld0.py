"""fresh load: title, slot 1, cheats"""
import sys,os
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\suspicious-heyrovsky-bbc597"
sys.path.insert(0,W+r"\scripts"); os.chdir(W); import e2e as e
t=e.Context(e.Game(),e.Log(),None); e.to_title(t); e.load_slot(t,1); print("loaded")
