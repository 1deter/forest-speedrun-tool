# costs.sh <build> <tag>: inside `alone`: fresh start, the fight (c1.py), fresh start, the ten steaks (rk.py). ~5 min a build
cd "$(dirname "$0")"; O=../../cost_$1_$2.txt
{ bash go2.sh $1 false; timeout 200 python c1.py; bash go2.sh $1 false; (cd ../../b8; timeout 200 python rk2.py $1$2); } > $O 2>&1; grep -E "==|killed|fires|took over|mean|WATCH|ESC|live|replay  *\(?|frames" $O | cut -c1-230
