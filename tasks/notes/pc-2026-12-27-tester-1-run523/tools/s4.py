exec(open("C:/ForestCopies/t89/size.py").read())
P=lambda:g.get("static:PlayerPreferences","Fov")
def press(x,y): s.bring_to_front(); s.point_at(x,y); time.sleep(.3); s.mouse(0,0,0,2); time.sleep(.1); s.mouse(0,0,0,4); time.sleep(1.2)
press(280,528); nums("1920x1080 picked in the list"); g.run("shot h3"); 
press(560,433); nums("then a press on the FOV bar"); print("Fov",P())
press(660,433); nums("and one at its right end"); print("Fov",P()); g.run("shot h4"); time.sleep(.6)
