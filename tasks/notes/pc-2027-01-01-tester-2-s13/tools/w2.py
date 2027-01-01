try:
    choose(2); ae("4 Alt+Enter"); choose(2); winst("4 BORDERLESS picked"); grab("v4")
    ae("5 Alt+Enter"); choose(1); time.sleep(3); winst("5 WINDOWED picked"); ae("5 Alt+Enter"); ae("5 Alt+Enter again","v5"); show("row",row())
finally: done()
