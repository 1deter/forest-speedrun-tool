exec(open("C:/ForestCopies/t108/c.py").read())
M="TitleSceneMain/TitleScreen/Menu/"
def ck(p): print(p, run('call "%s" GameObject.SendMessage OnClick'%p,"wait 1.5")[0].error or "ok")
ck(M+"Panel - Main/Button - SinglePlayer")
exec(open("C:/ForestCopies/t108/anonb2.py").read()); sys.exit()
b=[re.search(r"TitleSceneMain/\S.*?(?=  \()",l)[0] for l in run("type UIButton 9999 max=60")[0].lines if "TitleSceneMain/" in l]; print(b)
l=[x for x in b if re.search("Load|Continue",x.split("/")[-1])]; shot("a1")
if l: ck(l[0]); shot("a2"); sheet("a1","a2")
