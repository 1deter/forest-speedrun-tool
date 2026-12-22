#!/bin/bash
# push.sh "<message>": notes folder -> my branch, without touching the checkout
cd "C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/practical-chatterjee-cd9943"
B=claude/project-thread-1c5q8s; N=tasks/notes/pc-2026-12-22x-tester2
git fetch -q origin main; P=$(git rev-parse -q --verify refs/heads/$B || git rev-parse origin/main)
export GIT_INDEX_FILE="C:/ForestCopies/t21/idx"; git read-tree $P
for f in $(find C:/ForestCopies/t21/notes -type f); do h=$(git hash-object -w "$f"); git update-index --add --cacheinfo 100644,$h,$N/${f#C:/ForestCopies/t21/notes/}; done
C=$(printf '%s\n\nCo-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>\n' "$1" | git commit-tree $(git write-tree) -p $P)
unset GIT_INDEX_FILE; git update-ref refs/heads/$B $C && git push -q -u origin $B 2>&1 | tail -3; git log --oneline -1 $B; git show --stat --format= $B | tail -8
