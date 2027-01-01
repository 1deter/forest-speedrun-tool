try:
    choose(2); winst("BORDERLESS"); grab("v0")
    ae("1 Alt+Enter","v1"); show("row",row()); ae("2 Alt+Enter again","v2"); show("row",row())
    i=o4.mode_row(r); pic("v3-open-b"); ae("3 open page, Alt+Enter"); show("row, page left open",o4.value(r,i)); pic("v3-open-f"); ae("3 again"); show("row, page left open",o4.value(r,i)); pic("v3-open-b2"); o4.shut(r)
finally: done()
