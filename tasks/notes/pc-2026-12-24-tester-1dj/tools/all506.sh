cd "$(dirname "$0")"; O=../../cost506.txt; : > $O
for x in on1 off1 off2 on2; do v=true; case $x in off*) v=false;; esac
[ -n "$(python mypid.py)" ] && python m.py game '{"action":"close"}' | tail -1 >/dev/null; python cfg.py set Runs.RecordWorld=$v >>$O
bash go2.sh dev506 false >/dev/null 2>&1; [ $x = on2 ] && timeout 70 python watch506.py w1 >>$O 2>&1; timeout 80 python cost506.py $x >>$O 2>&1; done; python cfg.py set Runs.RecordWorld=true >>$O; echo DONE >>$O
