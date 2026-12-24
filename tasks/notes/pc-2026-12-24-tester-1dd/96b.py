from b import *
PR=M%"practice"; p=pos()
B("open Edit HUD","g1",after=.8); tab()
for n in ["cloth","stick","rock","leaf","skull","feather","tooth","bone","booze","watch","flare","coins","soda"]:
    B("hud "+n,after=.15)
sh("g2"); B("open Edit HUD","g3",after=.8); tab()
B("set feature paint off"); B("rebind paint","g4",enter=False); shut(); R(["tab settings","wait .4"]); sh("g5"); tab(); B("set feature paint on")
R(["go zzn","wait .5"]); B("set feature timing off","g6"); B("set feature timing on","g7")
said(p,r"ommand line: (ran|not)|xception|Run '|Feature|feature"); sheet("B",c=3,w=640)
