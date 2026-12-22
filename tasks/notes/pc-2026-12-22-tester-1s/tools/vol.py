"""vol.py <x0> <x1> <y>: drags the sound effects slider (1920-wide pixels) in ESC > OPTIONS > GAMEPLAY, back to the game"""
from g import *
x0,x1,y=[int(v) for v in sys.argv[1:4]]
key("01"); time.sleep(.8); click(216,548); time.sleep(.8); click(662,132); time.sleep(.6)
front(); I.point_at(x0,y); time.sleep(.1); safe(); I.mouse(0,0,0,2); time.sleep(.1)
for i in range(1,11): I.point_at(x0+(x1-x0)*i//10,y); time.sleep(.03)
I.mouse(0,0,0,4); time.sleep(.4); grab("o3",640,(80,500,800,760)); key("01"); time.sleep(.5); key("01"); time.sleep(.4); grab("o4",640)
