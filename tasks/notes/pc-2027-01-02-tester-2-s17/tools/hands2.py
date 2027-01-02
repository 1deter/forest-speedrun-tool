"""play-hands.py --run-file with round 2's categories (zz-two ends at a crafted bomb) instead of round 1's: the run file keeps
the categories it read at its start, and round 1's own all end at the first cave. Same arguments, run in the worktree's root."""
import importlib.util
import sys
s = importlib.util.spec_from_file_location("play_hands", "scripts/play-hands.py")
m = importlib.util.module_from_spec(s)
s.loader.exec_module(m)
m.RUN_FILE = 2
sys.exit(m.main(sys.argv[1:]))
