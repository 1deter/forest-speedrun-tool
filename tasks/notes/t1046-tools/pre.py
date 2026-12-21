"""Runs bridge lines before a quick.py run (e.g. stash the axe): pre.py "<line>" ["<line>" ...]."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
import quick
print(quick.bridge(sys.argv[1:]))
