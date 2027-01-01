#!/bin/bash
# do2.sh piece : f.py (find helpers) and s.py before it
cat f.py s.py > fs.py; bash do.sh $1 fs.py
