# clk.py name x,y ... : real click, a picture after each
exec(open("C:/ForestCopies/t91/c.py").read()); n=sys.argv[1]
for i,a in enumerate(sys.argv[2:]):
    x,y=a.split(","); subprocess.run([sys.executable,"scripts/sendinput.py","click","0.2",x,y,"left","0.1"],capture_output=True); time.sleep(1.5); shot(n+str(i))
