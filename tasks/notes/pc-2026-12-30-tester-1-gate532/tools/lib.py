import cap,win,time,subprocess,sys,os
S=os.path.dirname(os.path.abspath(__file__))
def pic(name,box=None):
    im=cap.grab(win.mine()); 
    if box:
        w,h=im.size; im=im.crop((int(box[0]*w),int(box[1]*h),int(box[2]*w),int(box[3]*h)))
    im.save(S+"/pics/"+name+".png"); return im
def roll(name,ev=0.03):
    d=S+"/film/"+name; os.makedirs(d,exist_ok=True)
    if os.path.exists(d+"/STOP"): os.remove(d+"/STOP")
    subprocess.Popen([sys.executable,S+"/film.py",d,str(ev)],cwd=S)
def cut(name): open(S+"/film/"+name+"/STOP","w").close()
