exec(open("C:/ForestCopies/t114/tools/c.py").read())
def press(k):
    L=run("type UIButton 9999 max=60")[0].lines; h=[re.search(r"#-?\d+",l)[0] for l in L if k in l]
    if not h: print("no",k,[l[:110] for l in L][:14]); return
    print(k,run("call %s GameObject.SendMessage OnClick"%h[0],"wait 1.5")[0].error or "ok")
press("ingle"); shot("a1"); press("Continue (load)"); shot("slots")
