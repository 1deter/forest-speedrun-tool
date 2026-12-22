"""t1017.py: starts the copy's exe with each set of arguments, 9 s each: is the dialog there, and has BepInEx written its log? Then ends its own process"""
import subprocess,time,os
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\sleepy-shtern-3093bc"; G=r"C:\ForestCopies\2"
def win(): return subprocess.run(["dotnet",W+r"\tools\BridgeMcp\bin\Release\net8.0\forest-bridge-mcp.dll","--windows"],cwd=W,capture_output=True,text=True,errors="replace").stdout.splitlines()
def mt(f):
    f=G+"\\"+f; return os.path.getmtime(f) if os.path.exists(f) else 0
S=["-screen-width","1920","-screen-height","1080","-screen-fullscreen","0"]
for a in ([],S,S+["-popupwindow"]):
    t=time.time(); p=subprocess.Popen([G+r"\TheForest.exe"]+a,cwd=G); seen=[]
    while time.time()-t<9:
        w=[x for x in win() if x.startswith("'")]; s=" ".join(w)+(" LOG" if mt(r"BepInEx\LogOutput.log")>t else "")
        if not seen or seen[-1][1]!=s: seen.append((round(time.time()-t,1),s))
        time.sleep(.3)
    print(a,"alive",p.poll() is None); [print("   ",*x) for x in seen]; p.kill(); p.wait(); time.sleep(1.5)
