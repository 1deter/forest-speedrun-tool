cd "$(dirname "$0")"; bash dep.sh $1; python slot.py && python g4s.py $2
