"""scripts/play-round.py with play-hands.py's guard: no save loads before the slot list was looked at (`play-hands.py ok` / `no`).
    python round-looked.py 35 --only 7 --by tester-2 --slot 5 --wait 7000
It changes nothing else of the round. From the repo's root."""
import importlib.util
import sys
from pathlib import Path
S = Path.cwd() / "scripts"
sys.path.insert(0, str(S))
spec = importlib.util.spec_from_file_location("play_hands", str(S / "play-hands.py"))
H = importlib.util.module_from_spec(spec)
spec.loader.exec_module(H)
P, box = H.play_round(), H.Box()
H.e2e.load_slot, play_all = H.guard(P, box, H.e2e.load_slot), P.play_all


def begun(*a, **k):
    box.empty()
    return play_all(*a, **k)


P.play_all = begun
sys.exit(P.main(sys.argv[1:]))
