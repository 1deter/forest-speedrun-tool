"""play-hands.py with the hands ready at the title screen, no save loaded (a piece loads with e2e.load_slot)."""
import importlib.util, sys, os
sys.path.insert(0,"scripts")
s=importlib.util.spec_from_file_location("play_hands","scripts/play-hands.py"); H=importlib.util.module_from_spec(s); s.loader.exec_module(H)
own=H.play_round
def pr():
    P=own(); f=P.find_round
    def find(n):
        m=f(n); m.START="title"; return m
    P.find_round=find; return P
H.play_round=pr
sys.exit(H.main(sys.argv[1:]))
