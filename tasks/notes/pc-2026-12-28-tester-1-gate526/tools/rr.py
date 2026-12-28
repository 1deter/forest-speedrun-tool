exec(open("C:/ForestCopies/t96/c.py").read())
import importlib.util,json; from pathlib import Path
_s=importlib.util.spec_from_file_location("pr","scripts/play-round.py"); PR=importlib.util.module_from_spec(_s); _s.loader.exec_module(PR)
FO=Path("C:/ForestCopies/t96/r"); FO.mkdir(exist_ok=True)
r=PR.Round(g,e2e.Log(),FO,print,26); r.step="g"; r.alone=True
F35=r.shared("35_fights"); S=r.shared("side_by_side"); X=r.shared("replays")
RUNS=e2e.CONFIG/"runs"
