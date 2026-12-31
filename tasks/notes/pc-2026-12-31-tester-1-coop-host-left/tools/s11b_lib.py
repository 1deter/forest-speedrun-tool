# step 11, part 2: save (the game's own JustSave), leave, CONTINUE into the same running game
from leave import *
from s11a import folder0
SV=os.path.join(os.environ["USERPROFILE"],"AppData","LocalLow","SKS","TheForest")
def files(): return {os.path.relpath(os.path.join(d,f),SV) for d,_,fs in os.walk(SV) for f in fs}
import shutil
