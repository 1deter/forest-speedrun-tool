"""stuck.py <n>: does each enemy still move? places now against 'later' of the last hide.py, then 6 s on"""
import b,sys
E="call static:RD%sEw "%sys.argv[1]
b.show(b.run(E+"Tag now\n"+E+"Diff later now\nwait 6\n"+E+"Tag now2\n"+E+"Diff now now2",60))
