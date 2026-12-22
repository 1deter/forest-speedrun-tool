"""w.py <name>: picture of copy 2 at 1280x720"""
import win,sys
from PIL import Image
o=r"C:\ForestCopies\t39\out\%s.jpg"%sys.argv[1];win.shot(o);Image.open(o).resize((1280,720)).save(o[:-4]+"-s.jpg")
