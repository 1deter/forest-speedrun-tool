exec(open("C:/ForestCopies/t108/c.py").read())
h=[re.search(r"#-?\d+",l)[0] for l in run("type UIButton 9999 max=60")[0].lines if "Continue (load)" in l][0]
print(run('call %s GameObject.SendMessage OnClick'%h,"wait 2")[0].error or "ok"); shot("a2")
