# up3.sh: the Dev build with both files, test config, borrowed save, probes, the two runs
S=/c/Users/user/AppData/Local/Temp/claude/s/157813887221/scratchpad; N=/c/Users/user/AppData/Local/Temp/claude/s/845316217212/scratchpad; bash $N/lock.sh take game --by tester-1 || exit 1
SP=~/AppData/LocalLow/SKS/TheForest/0/SinglePlayer; ls $SP; [ -d $SP/Slot1 ] || cp -r $S/slot1-out $SP/Slot1
cd $S/t/tools; bash tc.sh http://127.0.0.1:9; python cfg.py set Runs.RecordActors=true; python -c "
import sp10
for i in ('e2e-hitC','e2e-burnB'): sp10.spot(i); sp10.run(i,'60d25778')"
bash dep.sh dev510 2>&1 | tail -2; python sl1.py; python -c "
from h import *
R(['tab close','wait .5']); S('sl',w=640)"
