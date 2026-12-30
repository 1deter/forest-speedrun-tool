cd C:/ForestCopies/t118
for f in "$@"; do bash h/do.sh 400 < $f.txt > out/$f.out 2>&1; echo "=== $f $(date -u +%T)"; cut -c1-1100 out/$f.out; done
