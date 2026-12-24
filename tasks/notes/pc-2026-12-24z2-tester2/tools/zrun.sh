# y_run.sh <out> <script> [args]: runs, keeps the whole output, shows the end
o=C:/ForestCopies/t75/out/$1.txt; shift; timeout ${TMO:-115} python -u "$@" </dev/null > $o 2>&1; echo exit $?; grep -v "kinds\|^  LOG.*Exception.*Architect" $o | cut -c1-${W:-420} | tail -${N:-45}
