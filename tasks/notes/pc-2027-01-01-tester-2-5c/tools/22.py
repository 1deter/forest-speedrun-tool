f=S.nearest(r,"activateSledPush",15); l=g.run("get %s activateSledPush.transform.root"%f[0][0])[0].lines[0]; h=re.search(r"= (#-?\d+)",l).group(1)
show([q[:170] for q in g.run("inspect %s"%h,errors_ok=True)[0].lines][4:30])
