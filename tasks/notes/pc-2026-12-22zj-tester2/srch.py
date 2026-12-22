"""srch.py <pic> <words,..>: the search menu on screen for each word (typed as characters)"""
import b,key,click,sys,time,subprocess
h,_=click.window(); N=[]
for i,w in enumerate(sys.argv[2].split(",")):
    b.run("tab close\nwait .2\ncall BepInEx_Manager OverlayPlugin._host._modules[mainwindow].SlashPressed\nwait .5",20)
    key.text(h,w); time.sleep(.3); n="q%d"%i; N.append(n); b.run("shot %s\nwait .2"%n,20)
b.run("press Esc\nwait .3\ntab close",20)
subprocess.run([sys.executable,"img.py","../out/"+sys.argv[1],"640"]+N)
