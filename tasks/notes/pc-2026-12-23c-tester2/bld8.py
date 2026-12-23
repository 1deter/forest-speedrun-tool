"""bld8.py: builds the step 8 things (enemies off, creative): water collector, rock thrower, crane, trip wire, zipline 690,-735 -> 668,-711"""
from R import *
def one(tp,kind,pre=()): say([tp,"wait 1","~Bu Make "+kind,"wait .8"]+list(pre)+["~Bu Place","wait .6","~Bu Build","wait 1"],160)
q(["set static:Cheats NoEnemies true","set static:Cheats GodMode true","set static:Cheats Creative true"])
one("tp 650 95.1 -693 0 0","WaterCollector"); one("tp 657 95.1 -693 0 0","RockThrower"); one("tp 640 95.1 -693 0 0","Crane"); one("tp 664 95.1 -703 0 0","TrapTripWireMolotov")
one("tp 682 101 -731 130 0","Zipline",["~Z Gates 690 -735 668 -711","wait .6"])
