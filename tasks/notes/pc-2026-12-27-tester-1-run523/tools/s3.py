exec(open("C:/ForestCopies/t89/size.py").read())
P=lambda:g.get("static:PlayerPreferences","Fov")
nums("after the press"); setres(1920,1080); nums("1920x1080 asked for again"); g.run("wait 2"); nums("2 s later, nothing touched")
s.bring_to_front(); s.point_at(560,433); time.sleep(.5); nums("pointer on the bar")
s.mouse(0,0,0,s.MOUSE_DOWN_UP["left"][0]); t=time.time(); seen=None
while time.time()-t<1:
    h=s._game_window(); c=wintypes.RECT(); s.user32.GetClientRect(h,ctypes.byref(c))
    if (c.right,c.bottom)!=seen: seen=(c.right,c.bottom); print("  button down + %.2f s: client"%(time.time()-t),seen)
    time.sleep(.01)
s.mouse(0,0,0,s.MOUSE_DOWN_UP["left"][1]); time.sleep(.6); nums("button let go"); print("Fov",P())
pt=wintypes.POINT(); s.user32.GetCursorPos(ctypes.byref(pt)); h=s._game_window(); s.user32.ScreenToClient(h,ctypes.byref(pt)); print("pointer now at client",(pt.x,pt.y))
print(g.run("shot h2")[0].lines)
