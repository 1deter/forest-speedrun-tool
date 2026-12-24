"""e2elocal.py <journeys>: the suite with its clean-up pointed at the local site, never the live one"""
import sys,os
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\elegant-shtern-a32942\scripts"; sys.path.insert(0,W); os.chdir(os.path.dirname(W))
import site5,e2e,game_root as G
e2e.SITE=site5.B; was=G.user_env
def env(n): return site5.tok("admin") if n=="FOREST_SITE_ADMIN_TOKEN" else was(n)
G.user_env=env; e2e.G.user_env=env
sys.exit(e2e.main(["--by","tester-3"]+sys.argv[1:]))
