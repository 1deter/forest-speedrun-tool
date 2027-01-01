try:
    choose(2); ae("6 Alt+Enter"); combo(0x12,0x09)
    for k in range(6): time.sleep(0.5); winst("6 away %.1f s"%(0.5*(k+1)))
    combo(0x12,0x09); time.sleep(1.5); winst("6 Alt+Tab back")
    front(); time.sleep(1.5); winst("6 in front"); grab("v6"); show("row",row())
    ae("6 then Alt+Enter","v6b"); show("row",row())
    combo(0x12,0x09); time.sleep(1.5); winst("7 Alt+Tab away"); u.ShowWindow(hw,6); time.sleep(2); winst("7 minimised"); u.ShowWindow(hw,9); time.sleep(0.5); SI.bring_to_front(); time.sleep(1.5); winst("7 back"); grab("v7"); show("row",row())
finally: done()
