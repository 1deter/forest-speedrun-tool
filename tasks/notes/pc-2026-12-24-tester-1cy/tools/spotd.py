"""spotd.py: spots0 plus the cave-door spot (timer starts on leaving the box)"""
import spots0 as s
t=open(s.S,encoding="utf-8").read()
t+="\n[segment]\nid       = s-17120000000a\nname     = zz door\ncategory = Segments\nspawn    = 598.94 69.11 940.89 104 0\nstart    = box 598.94 69.11 940.89 1.6 4 1.6\nend      = box 900 -200 1500 2 2 2\n"
open(s.S,"w",encoding="utf-8").write(t)
