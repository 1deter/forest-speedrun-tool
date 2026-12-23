import subprocess,os
from concurrent.futures import ThreadPoolExecutor
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\frosty-euclid-8dabde\docs\mocks\T-1033.html"
s=open(W,encoding="utf-8").read(); H=os.getcwd(); os.makedirs("mk",exist_ok=True)
ST=[("EDIT: THE SENT BOX",0),("NEW LINK PASTED",0),("SEND AGAIN FAILED",0),("REJECTED",0),("REJECTED: SEND AGAIN",0),("ASKING",0),("DELETING",0),("DELETED",0),("NOT DELETED",0),("RIGHT AFTER A SEND",0),("VERIFIED",1),("REJECTED",1)]
def one(k):
    n,i=ST[k]; f=os.path.join(H,"mk","%d.html"%k)
    js='<script>setTimeout(function(){var b=[].filter.call(document.querySelectorAll("button,a,span,div"),function(e){return !e.children.length&&e.textContent.trim().toUpperCase()==%r});b[%d].click()},300)</script>'%(n,i)
    j=s.rfind("</body>"); t=s[:j]+js+s[j:] if j>0 else s+js
    open(f,"w",encoding="utf-8").write(t)
    subprocess.run([r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe","--headless","--disable-gpu","--user-data-dir="+os.path.join(H,"edge%d"%(k%3)),"--window-size=1500,1080","--virtual-time-budget=3000","--screenshot="+f[:-4]+"png","file:///"+f.replace("\\","/")],timeout=30,capture_output=True)
def lane(m): [one(k) for k in range(m,len(ST),3)]
with ThreadPoolExecutor(3) as x: list(x.map(lane,range(3)))
from PIL import Image,ImageDraw
im=Image.new("RGB",(1500,4*360))
for k in range(len(ST)):
    try: a=Image.open("mk/%d.png"%k).convert("RGB").resize((500,360)); ImageDraw.Draw(a).text((5,340),str(ST[k]),fill=(0,255,0)); im.paste(a,((k%3)*500,(k//3)*360))
    except Exception as e: print(k,e)
im.save("m2.jpg",quality=85)
