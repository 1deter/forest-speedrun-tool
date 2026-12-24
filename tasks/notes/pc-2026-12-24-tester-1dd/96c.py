from b import *
p=pos()
B("set feature paint off"); B("open settings general","h1",after=.7); tab(); B("open views","h2",after=.7); tab(); B("set feature paint on")
B("rebind abort run f6"); B("open settings keys","h3",after=.6); tab()
B("rebind abort run default"); B("rebind abort run none"); B("open settings keys","h4",after=.6); tab()
B("rebind abort run shift+f6"); B('rebind abort run "keypad 5"'); B("rebind abort run w","h5"); B('rebind abort run "mouse 0"',"h6"); shut(); B('rebind abort run "left mouse"',"h7"); shut()
B("rebind abort run shift+f6")
said(p,r"ommand line: (ran|not)|xception|ebound|key"); sheet("B",c=3,w=640)
