"""fps.py <label> <games: 1|2|12> <focus: 1|2|0>: frames per second over 8 s, cpu cores, memory, gpu"""
import sys,os,time,re,subprocess as S,ctypes,threading
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\serene-wescoff-b08774\.claude\worktrees\forest-game-2"
sys.path.insert(0,W+r"\scripts"); sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import quick as q, sendinput as si
R={"1":r"C:\Program Files (x86)\Steam\steamapps\common\The Forest","2":r"C:\ForestCopies\2"}
def use(g): q.DIR=R[g]+r"\BepInEx\config\ForestOverlay\bridge"; q.IN=q.DIR+r"\in.txt"; q.OUT=q.DIR+r"\out.txt"
label,games,focus=sys.argv[1:4]
if focus=="0": h=ctypes.windll.user32.FindWindowW("Shell_TrayWnd",None); print("desktop front:",si._switch(h,True))
else: si.game_root=lambda:R[focus]; print("front:",si.bring_to_front())
time.sleep(1.5)
def rd(g):
    use(g); t=q.bridge([q.FR,q.RT]); return [float(x) for x in re.findall(r"= ([\d.]+)",t)][:2]
def cpu():
    o=S.run(["powershell","-NoProfile","-Command","Get-Process TheForest | % { \"$($_.Id) $($_.TotalProcessorTime.TotalSeconds) $([int]($_.WorkingSet64/1MB)) $($_.Path)\" }"],capture_output=True,text=True).stdout
    return {l.split(" ",3)[3].strip():(float(l.split()[1]),int(l.split()[2])) for l in o.splitlines() if l.strip()}
a={g:rd(g) for g in games}; c0=cpu(); t0=time.time(); gp=[]
while time.time()-t0<8:
    gp.append(int(S.run(["nvidia-smi","--query-gpu=utilization.gpu","--format=csv,noheader,nounits"],capture_output=True,text=True).stdout)); time.sleep(.4)
c1=cpu(); dt=time.time()-t0; b={g:rd(g) for g in games}
for g in games:
    p=R[g]+r"\TheForest.exe"; print("%s game %s: %.1f fps, %.1f cores, %d MB"%(label,g,(b[g][0]-a[g][0])/(b[g][1]-a[g][1]),(c1[p][0]-c0[p][0])/dt,c1[p][1]))
print("gpu %d %% mean, front window still ok: %s"%(sum(gp)/len(gp),focus=="0" or si.game_focused()))
